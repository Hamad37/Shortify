using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shortify.BLL.DTOs;
using Shortify.DAL.Entities;

namespace Shortify.IntegrationTests;

public partial class LinkEndpointTests
{
    [Fact]
    public async Task Anonymous_requests_cannot_manage_links_or_view_analytics()
    {
        using var client = AnonymousClient();
        foreach (var path in new[] { "/api/auth/me", "/api/links", "/api/links/1",
            "/api/analytics/overview", "/api/links/1/analytics" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/links", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PatchAsJsonAsync("/api/links/1", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync("/api/links/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("http://localhost/api/auth/csrf")).StatusCode);
    }

    [Fact]
    public async Task Session_requires_csrf_and_only_returns_the_email()
    {
        using var client = AnonymousClient();
        var credentials = new { email = Email, password };
        foreach (var action in new[] { "register", "login" })
            await AssertProblem(await client.PostAsJsonAsync("/api/auth/" + action, credentials), HttpStatusCode.Forbidden);

        await SetCsrfAsync(client);
        await AssertProblem(await client.PostAsJsonAsync("/api/auth/register", new { email = Email, password = "short" }),
            HttpStatusCode.BadRequest);
        var registered = await client.PostAsJsonAsync("/api/auth/register", credentials);
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        var cookie = Assert.Single(registered.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-Shortify="));
        foreach (var flag in new[] { "secure", "httponly", "samesite=strict", "path=/" })
            Assert.Contains(flag, cookie, StringComparison.OrdinalIgnoreCase);

        foreach (var message in new[] { registered, await client.GetAsync("/api/auth/me") })
        {
            var account = await message.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Single(account.EnumerateObject());
            Assert.Equal(Email, account.GetProperty("email").GetString());
        }
        // The pre-login token cannot authorize a signed-in request.
        await AssertProblem(await client.PostAsJsonAsync("/api/links", new CreateLinkRequest(destination)), HttpStatusCode.Forbidden);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        await AssertProblem(await client.PostAsync("/api/auth/logout", null), HttpStatusCode.Forbidden);
        await SetCsrfAsync(client);
        var link = await CreateAsync(client);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        await AssertProblem(await client.PatchAsJsonAsync($"/api/links/{link.Id}", new { isActive = false }), HttpStatusCode.Forbidden);
        await AssertProblem(await client.DeleteAsync($"/api/links/{link.Id}"), HttpStatusCode.Forbidden);
        await SetCsrfAsync(client);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        await SetCsrfAsync(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/register", credentials)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login",
            new { email = Email, password = password + "!" })).StatusCode);
        var login = await client.PostAsJsonAsync("/api/auth/login", credentials);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(link, await client.GetFromJsonAsync<LinkResponse>($"/api/links/{link.Id}"));
    }

    [Fact]
    public async Task Lockout_blocks_correct_password_after_five_failures()
    {
        using var client = await Client();
        (await client.PostAsync("/api/auth/logout", null)).EnsureSuccessStatusCode();
        await SetCsrfAsync(client);
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login",
                new { email = Email, password = password + "!" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login",
            new { email = Email, password })).StatusCode);
        await using var db = database.CreateContext();
        Assert.True((await db.Users.SingleAsync(u => u.Email == Email)).LockoutEnd > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Submitted_owner_fields_cannot_transfer_links()
    {
        using var first = await Client();
        using var second = await Client(email: "second-" + Email);
        await using var db = database.CreateContext();
        var other = await db.Users.SingleAsync(u => u.Email == "second-" + Email);
        var response = await first.PostAsJsonAsync("/api/links", new { originalUrl = destination, userId = other.Id });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var link = await response.Content.ReadFromJsonAsync<LinkResponse>();
        var path = $"/api/links/{link!.Id}";
        await AssertProblem(await first.PatchAsJsonAsync(path, new { userId = other.Id }), HttpStatusCode.BadRequest);
        await AssertProblem(await second.GetAsync(path), HttpStatusCode.NotFound);
        Assert.Equal(link, await first.GetFromJsonAsync<LinkResponse>(path));
    }

    [Fact]
    public async Task Authentication_has_a_shared_rate_limit()
    {
        using var client = AnonymousClient(lowLimits: true);
        await SetCsrfAsync(client);
        var credentials = new { email = Email, password };
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", credentials)).StatusCode);
        var response = await client.PostAsJsonAsync("/api/auth/register", credentials);
        await AssertProblem(response, HttpStatusCode.TooManyRequests);
        Assert.NotNull(response.Headers.RetryAfter);
    }

    [Fact]
    public async Task Only_owners_see_or_change_links_and_clicks_but_anyone_can_redirect()
    {
        using var first = await Client();
        using var second = await Client(email: "second-" + Email);
        using var visitor = AnonymousClient();
        var a = await CreateAsync(first, "A");
        var b = await CreateAsync(second, "B");
        await using var db = database.CreateContext();
        var legacy = new ShortLink { OriginalUrl = destination, ShortCode = alias };
        db.Add(legacy);
        await db.SaveChangesAsync();

        foreach (var code in new[] { a.ShortCode, b.ShortCode, b.ShortCode, legacy.ShortCode })
            Assert.Equal(HttpStatusCode.Found, (await visitor.GetAsync("/" + code)).StatusCode);
        Assert.Equal(HttpStatusCode.Found, (await visitor.GetAsync("http://localhost/" + legacy.ShortCode)).StatusCode);

        foreach (var (client, own, other, clicks) in new[] { (first, a, b, 1), (second, b, a, 2) })
        {
            foreach (var id in new[] { other.Id, legacy.Id })
            {
                var path = $"/api/links/{id}";
                await AssertProblem(await client.GetAsync(path), HttpStatusCode.NotFound);
                await AssertProblem(await client.GetAsync(path + "/analytics"), HttpStatusCode.NotFound);
                await AssertProblem(await client.PatchAsJsonAsync(path, new { isActive = false }), HttpStatusCode.NotFound);
                await AssertProblem(await client.DeleteAsync(path), HttpStatusCode.NotFound);
            }
            var list = await client.GetFromJsonAsync<LinkPage>("/api/links");
            Assert.Equal(1, list!.TotalCount);
            Assert.Equal(own.Id, Assert.Single(list.Items).Id);
            Assert.Equal(clicks, list.Items[0].ClickCount);
            var overview = await client.GetFromJsonAsync<AnalyticsResponse>("/api/analytics/overview");
            Assert.Equal(clicks, overview!.TotalClicks);
            Assert.Equal(own.Id, Assert.Single(overview.TopLinks).Id);
            var details = await client.GetFromJsonAsync<AnalyticsResponse>($"/api/links/{own.Id}/analytics");
            Assert.Equal(clicks, details!.TotalClicks);
        }
        Assert.Null((await db.ShortLinks.AsNoTracking().SingleAsync(l => l.Id == legacy.Id)).UserId);
    }
}
