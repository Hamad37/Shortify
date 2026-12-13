using Microsoft.EntityFrameworkCore;
using Shortify.BLL.DTOs;
using Shortify.DAL;

namespace Shortify.BLL.Services;

public interface IAnalyticsService
{
    Task<AnalyticsResponse> GetAsync(long? linkId, int days, CancellationToken cancellationToken);
}

public sealed class AnalyticsService(AppDbContext db, CurrentUser user, ILinkManagementService management, TimeProvider clock)
    : IAnalyticsService
{
    public async Task<AnalyticsResponse> GetAsync(long? linkId, int days, CancellationToken cancellationToken)
    {
        var window = new AnalyticsWindow(clock.GetUtcNow(), days);
        var clicks = db.ClickEvents.Where(click =>
            click.ShortLink.UserId == user.RequiredId && click.ShortLink.DeletedAt == null &&
            click.ClickedAt >= window.Start && click.ClickedAt <= window.AsOf);

        LinkResponse? link = null;
        if (linkId is long id)
        {
            link = await management.GetAsync(id, cancellationToken);
            clicks = clicks.Where(click => click.ShortLinkId == id);
        }

        var counts = await clicks.GroupBy(click => click.ClickedAt.Date)
            .Select(group => new { Day = group.Key, Count = group.LongCount() })
            .ToDictionaryAsync(row => row.Day, row => row.Count, cancellationToken);

        var daily = window.FillDays(counts);
        List<TopLink> top = [];
        if (linkId == null && counts.Count > 0)
        {
            top = await clicks
                .GroupBy(click => new { click.ShortLinkId, click.ShortLink.ShortCode, click.ShortLink.Title })
                .OrderByDescending(group => group.LongCount()).ThenBy(group => group.Key.ShortLinkId)
                .Take(5)
                .Select(group => new TopLink(group.Key.ShortLinkId, group.Key.ShortCode,
                    group.Key.Title, group.LongCount()))
                .ToListAsync(cancellationToken);
        }

        return new AnalyticsResponse(daily.Sum(day => day.Clicks), daily[^1].Clicks, daily, top, link);
    }
}
