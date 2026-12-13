using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shortify.BLL.DTOs;

namespace Shortify.IntegrationTests;

public partial class LinkEndpointTests
{
    [Theory]
    [InlineData("2099-01-01")]
    [InlineData("2099-01-01T12:30:00")]
    public async Task Expiration_requires_an_explicit_offset_on_create_and_update(string expiresAt)
    {
        using var client = await Client();
        var link = await CreateAsync(client);
        var path = $"/api/links/{link.Id}";
        await AssertProblem(await client.PostAsJsonAsync("/api/links", new { originalUrl = destination, expiresAt }),
            HttpStatusCode.BadRequest);
        await AssertProblem(await client.PatchAsJsonAsync(path, new { expiresAt }), HttpStatusCode.BadRequest);
        Assert.Null((await client.GetFromJsonAsync<LinkResponse>(path))!.ExpiresAt);
        var result = await client.PatchAsJsonAsync(path, new { expiresAt = "2099-01-01T12:30:00+03:00" });
        Assert.Equal(new DateTimeOffset(2099, 1, 1, 9, 30, 0, TimeSpan.Zero),
            (await result.Content.ReadFromJsonAsync<LinkResponse>())!.ExpiresAt);
    }

    private async Task<LinkResponse> CreateAsync(HttpClient client, string suffix = "", DateTimeOffset? expires = null)
    {
        var request = new CreateLinkRequest(destination, alias + suffix, expires, "Title-" + alias + suffix);
        var response = await client.PostAsJsonAsync("/api/links", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LinkResponse>())!;
    }

    [Fact]
    public async Task List_filters_searches_counts_and_pages_in_stable_order()
    {
        using var client = await Client();
        var expired = await CreateAsync(client, "X", clock.Now.AddMinutes(1));
        clock.Now = clock.Now.AddMinutes(2);
        var disabled = await CreateAsync(client, "D");
        var active = await CreateAsync(client, "A");
        (await client.PatchAsJsonAsync($"/api/links/{disabled.Id}", new { isActive = false })).EnsureSuccessStatusCode();
        await client.GetAsync("/" + active.ShortCode);
        await client.GetAsync("/" + active.ShortCode);

        async Task<LinkPage> Page(string query) =>
            (await client.GetFromJsonAsync<LinkPage>("/api/links?" + query))!;

        var search = "search=" + Uri.EscapeDataString(destination);
        var first = await Page(search + "&pageSize=1&sortBy=clickCount");
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(active.Id, Assert.Single(first.Items).Id);
        Assert.Equal(2, first.Items[0].ClickCount);
        Assert.Equal(disabled.Id, Assert.Single((await Page(search + "&page=2&pageSize=1&sortBy=clickCount")).Items).Id);
        Assert.Empty((await Page(search + "&page=4&pageSize=1")).Items);
        Assert.Equal(expired.Id, (await Page(search + "&sortOrder=asc")).Items[0].Id);
        Assert.Equal(active.Id, (await Page(search + "&sortBy=clickCount&sortOrder=asc")).Items.Last().Id);

        foreach (var (status, id) in new[] { ("active", active.Id), ("disabled", disabled.Id), ("expired", expired.Id) })
        {
            var item = Assert.Single((await Page(search + "&status=" + status)).Items);
            Assert.Equal(id, item.Id);
            Assert.Equal(status, item.Status);
        }

        Assert.Equal(active.Id, Assert.Single((await Page("search=Title-" + active.ShortCode)).Items).Id);
        await client.PatchAsJsonAsync($"/api/links/{active.Id}", new { title = "Changed" });
        Assert.Equal(active.Id, Assert.Single((await Page("search=" + active.ShortCode)).Items).Id);
    }

    [Fact]
    public async Task Patch_preserves_omitted_fields_and_clears_nullable_fields()
    {
        using var client = await Client();
        var link = await CreateAsync(client, expires: clock.Now.AddDays(1));
        var path = $"/api/links/{link.Id}";
        var disabled = await client.PatchAsJsonAsync(path, new { isActive = false, title = "Changed" });
        Assert.Equal(HttpStatusCode.OK, disabled.StatusCode);
        var edited = await disabled.Content.ReadFromJsonAsync<LinkResponse>();
        Assert.Equal(link.ExpiresAt, edited!.ExpiresAt);
        Assert.Equal("Changed", edited.Title);
        Assert.Equal("disabled", edited.Status);
        await AssertProblem(await client.GetAsync("/" + alias), HttpStatusCode.NotFound);

        clock.Now = clock.Now.AddDays(2);
        var expired = await client.GetFromJsonAsync<LinkResponse>(path);
        Assert.Equal("expired", expired!.Status);
        var update = new { title = (string?)null, expiresAt = (DateTimeOffset?)null,
            originalUrl = destination + "-updated", isActive = true };
        (await client.PatchAsJsonAsync(path, update)).EnsureSuccessStatusCode();
        var redirect = await client.GetAsync("/" + alias);
        Assert.Equal(HttpStatusCode.Found, redirect.StatusCode);
        Assert.Equal(update.originalUrl, redirect.Headers.Location!.OriginalString);
        var current = await client.GetFromJsonAsync<LinkResponse>(path);
        Assert.Equal(alias, current!.ShortCode);
        Assert.Null(current.Title);
        Assert.Null(current.ExpiresAt);
        Assert.Equal(clock.Now, current.UpdatedAt);
        Assert.Equal(1, current.ClickCount);
        Assert.Equal("active", current.Status);
    }

    [Fact]
    public async Task Invalid_changes_are_rejected_without_mutation()
    {
        using var client = await Client();
        var link = await CreateAsync(client);
        var path = $"/api/links/{link.Id}";
        foreach (var patch in new object[] { new { shortCode = "abc" }, new { customAlias = "abc" },
            new { originalUrl = "file:///example", title = "changed" }, new { expiresAt = clock.Now } })
            await AssertProblem(await client.PatchAsJsonAsync(path, patch), HttpStatusCode.BadRequest);
        Assert.Equal(link, await client.GetFromJsonAsync<LinkResponse>(path));
        foreach (var query in new[] { "sortBy=title", "sortOrder=random", "status=missing", "pageSize=101" })
            await AssertProblem(await client.GetAsync("/api/links?" + query), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Soft_delete_hides_link_keeps_history_and_reserves_code()
    {
        using var client = await Client();
        var link = await CreateAsync(client);
        var path = $"/api/links/{link.Id}";
        await client.GetAsync("/" + alias);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(path)).StatusCode);
        await AssertProblem(await client.GetAsync(path), HttpStatusCode.NotFound);
        await AssertProblem(await client.DeleteAsync(path), HttpStatusCode.NotFound);
        await AssertProblem(await client.PatchAsJsonAsync(path, new { isActive = true }), HttpStatusCode.NotFound);
        await AssertProblem(await client.GetAsync("/" + alias), HttpStatusCode.NotFound);
        Assert.Empty((await client.GetFromJsonAsync<LinkPage>("/api/links?search=" + alias))!.Items);
        await AssertProblem(await client.PostAsJsonAsync("/api/links", new CreateLinkRequest(destination, alias)),
            HttpStatusCode.Conflict);
        await using var db = database.CreateContext();
        Assert.True(await db.ShortLinks.AnyAsync(l => l.Id == link.Id && l.DeletedAt != null && l.ClickEvents.Count == 1));
    }

    [Fact]
    public async Task Policies_have_independent_quotas_and_report_retry_time()
    {
        using var client = await Client(lowLimits: true);
        var link = await CreateAsync(client);
        (await client.GetAsync("/api/links")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Found, (await client.GetAsync("/" + alias)).StatusCode);

        foreach (var rejection in new[] { await client.GetAsync($"/api/links/{link.Id}"),
            await client.GetAsync("/api/analytics/overview"), await client.GetAsync($"/api/links/{link.Id}/analytics"),
            await client.GetAsync("/" + alias), await client.PostAsJsonAsync("/api/links", new CreateLinkRequest(destination)) })
        {
            await AssertProblem(rejection, HttpStatusCode.TooManyRequests);
            Assert.NotNull(rejection.Headers.RetryAfter);
        }
        await using var db = database.CreateContext();
        Assert.Equal(1, await db.ClickEvents.CountAsync(c => c.ShortLinkId == link.Id));
    }
}
