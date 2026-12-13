using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shortify.BLL.DTOs;
using Shortify.DAL.Entities;

namespace Shortify.IntegrationTests;

public partial class LinkEndpointTests
{
    [Fact]
    public async Task Overview_and_details_count_only_eligible_requests_in_each_utc_range()
    {
        using var client = await Client();
        await using var db = database.CreateContext();
        clock.Now = new DateTimeOffset(2032, 3, 1, 12, 0, 0, TimeSpan.Zero);
        var owner = await db.Users.SingleAsync(user => user.Email == Email);
        var midnight = clock.Now.AddHours(-12);
        ShortLink Seed(string suffix, params DateTimeOffset[] timestamps)
        {
            var row = new ShortLink { UserId = owner.Id, OriginalUrl = destination, ShortCode = alias + suffix,
                CreatedAt = midnight.AddDays(-100) };
            foreach (var timestamp in timestamps)
                row.ClickEvents.Add(new ClickEvent { ClickedAt = timestamp });
            db.ShortLinks.Add(row);
            return row;
        }

        var active = Seed("A", midnight.AddDays(-89), midnight.AddDays(-29),
            midnight.AddDays(-6).AddTicks(-1), midnight.AddDays(-6),
            midnight.AddTicks(-1), midnight, clock.Now, clock.Now.AddTicks(1));
        var disabled = Seed("B", midnight.AddDays(-1));
        disabled.IsActive = false;
        var expired = Seed("C", midnight.AddDays(-2));
        expired.ExpiresAt = midnight;
        var deleted = Seed("D", midnight.AddDays(-1));
        deleted.DeletedAt = midnight;
        var empty = Seed("E", midnight.AddDays(-90));
        await db.SaveChangesAsync();

        foreach (var (days, expected) in new[] { (7, 6), (30, 8), (90, 9) })
        {
            var overview = await client.GetFromJsonAsync<AnalyticsResponse>($"/api/analytics/overview?days={days}");
            Assert.Equal(expected, overview!.TotalClicks);
            Assert.Equal(2, overview.ClicksToday);
            Assert.Equal(days, overview.DailyClicks.Count);
            Assert.Equal(1, overview.DailyClicks[0].Clicks);
            Assert.Equal(0, overview.DailyClicks[^4].Clicks);
            Assert.Equal(new[] { active.Id, disabled.Id, expired.Id }, overview.TopLinks.Select(l => l.Id));
            Assert.Equal(expected - 2, overview.TopLinks[0].Clicks);

            var detail = await client.GetFromJsonAsync<AnalyticsResponse>($"/api/links/{active.Id}/analytics?days={days}");
            Assert.Equal(active.Id, detail!.Link!.Id);
            Assert.Equal(expected - 2, detail.TotalClicks);
            Assert.Equal(2, detail.ClicksToday);
            Assert.Empty(detail.TopLinks);
        }

        foreach (var row in new[] { disabled, expired, empty })
        {
            var detail = await client.GetFromJsonAsync<AnalyticsResponse>($"/api/links/{row.Id}/analytics");
            Assert.Equal(7, detail!.DailyClicks.Count);
            Assert.Equal(row == empty ? 0 : 1, detail.TotalClicks);
        }
        await AssertProblem(await client.GetAsync($"/api/links/{deleted.Id}/analytics"), HttpStatusCode.NotFound);
        await AssertProblem(await client.GetAsync("/api/links/-1/analytics"), HttpStatusCode.NotFound);
        await AssertProblem(await client.GetAsync("/api/analytics/overview?days=14"), HttpStatusCode.BadRequest);
    }
}
