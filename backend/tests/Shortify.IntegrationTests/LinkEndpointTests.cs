using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shortify.BLL.DTOs;
using Shortify.BLL.Services;
using Shortify.DAL.Entities;
using Xunit.Abstractions;

namespace Shortify.IntegrationTests;

[Collection("SQL Server")]
public partial class LinkEndpointTests(DatabaseFixture database, ITestOutputHelper output) : IAsyncLifetime
{
    private string destination = $"https://example.org/{Guid.NewGuid():N}?a=1#intro";
    private readonly string alias = "Demo-" + Guid.NewGuid().ToString("N")[..10];
    private readonly TestClock clock = new();
    private readonly WebApplicationFactory<Program> factory = new();

    private string Email => alias + "@example.test";
    private readonly string password = Guid.NewGuid().ToString("N") + "Az1!";

    private async Task<HttpClient> Client(IShortCodeGenerator? generator = null, bool lowLimits = false, string? email = null)
    {
        var client = AnonymousClient(generator, lowLimits);
        await SetCsrfAsync(client);
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email = email ?? Email, password });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await SetCsrfAsync(client);
        return client;
    }

    private static async Task SetCsrfAsync(HttpClient client)
    {
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        var csrf = await client.GetFromJsonAsync<Dictionary<string, string>>("/api/auth/csrf");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf!["token"]);
    }

    private HttpClient AnonymousClient(IShortCodeGenerator? generator = null, bool lowLimits = false)
    {
        var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("PublicBaseUrl", "https://short.test/");
            if (lowLimits)
            {
                builder.UseSetting("RateLimiting:Authentication", "1");
                builder.UseSetting("RateLimiting:Management", "1");
                builder.UseSetting("RateLimiting:Creation", "1");
                builder.UseSetting("RateLimiting:Redirect", "1");
            }
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped(_ => database.CreateContext());
                services.ConfigureApplicationCookie(options => options.TimeProvider = TimeProvider.System);
                services.AddSingleton<TimeProvider>(clock);
                if (generator != null)
                    services.AddSingleton(generator);
            });
        });

        return host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await factory.DisposeAsync();
        await using var db = database.CreateContext();
        // HTTP requests commit independently. Clean up only this test's unique destination.
        string[] targets = [destination, destination + "-updated"];
        await db.ClickEvents.Where(c => targets.Contains(c.ShortLink.OriginalUrl)).ExecuteDeleteAsync();
        await db.ShortLinks.Where(l => targets.Contains(l.OriginalUrl)).ExecuteDeleteAsync();
        await db.Users.Where(user => user.Email == Email || user.Email == "second-" + Email).ExecuteDeleteAsync();
    }

    private static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal((int)expected, problem!.Status);
        Assert.NotEmpty(problem.Title!);
    }

    [Fact]
    public async Task Creation_uses_configured_base_and_each_redirect_records_one_click()
    {
        using var client = await Client();
        var response = await client.PostAsJsonAsync("/api/links", new CreateLinkRequest(destination));
        output.WriteLine($"POST {destination} => {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var link = await response.Content.ReadFromJsonAsync<LinkResponse>();
        Assert.Matches("^[a-zA-Z0-9]{7}$", link!.ShortCode);
        Assert.Equal("https://short.test/" + link.ShortCode, link.ShortUrl);
        Assert.Equal(link.ShortUrl, response.Headers.Location!.AbsoluteUri);
        for (var i = 0; i < 2; i++)
        {
            var redirect = await client.GetAsync("/" + link.ShortCode);
            output.WriteLine($"GET /{link.ShortCode} => {(int)redirect.StatusCode} {redirect.Headers.Location} {redirect.Headers.CacheControl}");
            Assert.Equal(HttpStatusCode.Found, redirect.StatusCode);
            Assert.Equal(destination, redirect.Headers.Location!.AbsoluteUri);
            Assert.True(redirect.Headers.CacheControl!.NoStore);
        }

        await using var db = database.CreateContext();
        Assert.Equal(2, await db.ClickEvents.CountAsync(c => c.ShortLinkId == link.Id));
    }

    [Fact]
    public async Task Unicode_destination_has_an_ascii_location_header()
    {
        destination = $"https://bücher.example/{alias}/café";
        using var client = await Client();
        var created = await client.PostAsJsonAsync("/api/links", new CreateLinkRequest(destination, alias));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var redirect = await client.GetAsync("/" + alias);
        Assert.Equal(HttpStatusCode.Found, redirect.StatusCode);
        Assert.Equal($"https://xn--bcher-kva.example/{alias}/caf%C3%A9", redirect.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Malformed_json_returns_a_safe_validation_problem()
    {
        using var client = await Client();
        using var body = new StringContent("{", System.Text.Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/links", body);
        await AssertProblem(response, HttpStatusCode.BadRequest);
        Assert.DoesNotContain("JsonException", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Invalid_requests_return_problems()
    {
        using var client = await Client();
        foreach (var request in new[]
        {
            new CreateLinkRequest(null),
            new CreateLinkRequest("https://short.test/recursive"),
            new CreateLinkRequest("ftp://example.org"),
            new CreateLinkRequest(destination, "a/b"),
            new CreateLinkRequest(destination, "OpenApi"),
            new CreateLinkRequest(destination, ExpiresAt: clock.GetUtcNow())
        })
            await AssertProblem(await client.PostAsJsonAsync("/api/links", request), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Concurrent_alias_claims_have_one_winner_and_case_is_preserved()
    {
        using var client = await Client();
        var request = new CreateLinkRequest(destination, alias);
        var responses = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => client.PostAsJsonAsync("/api/links", request)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        foreach (var response in responses.Where(r => !r.IsSuccessStatusCode))
            await AssertProblem(response, HttpStatusCode.Conflict);

        await AssertProblem(await client.GetAsync("/" + alias.ToLowerInvariant()), HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.Found, (await client.GetAsync("/" + alias)).StatusCode);
    }

    [Fact]
    public async Task Expiration_is_inclusive_and_failed_redirects_do_not_count()
    {
        using var client = await Client();
        var expires = clock.GetUtcNow().AddMinutes(1);
        var response = await client.PostAsJsonAsync("/api/links", new CreateLinkRequest(destination, alias, expires));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        clock.Now = expires;
        await AssertProblem(await client.GetAsync("/" + alias), HttpStatusCode.Gone);

        await using var db = database.CreateContext();
        var link = await db.ShortLinks.SingleAsync(l => l.ShortCode == alias);
        link.IsActive = false;
        await db.SaveChangesAsync();
        await AssertProblem(await client.GetAsync("/" + alias), HttpStatusCode.NotFound);
        link.IsActive = true;
        link.DeletedAt = expires;
        await db.SaveChangesAsync();
        await AssertProblem(await client.GetAsync("/" + alias), HttpStatusCode.NotFound);
        Assert.False(await db.ClickEvents.AnyAsync(c => c.ShortLinkId == link.Id));
    }

    [Fact]
    public async Task Generator_skips_reserved_routes_retries_duplicates_and_stops_at_five()
    {
        var first = "X" + alias[^6..];
        var second = "Y" + alias[^6..];
        var generator = new SequenceGenerator("OpenAPI", first, second);
        using var client = await Client(generator);
        var request = new CreateLinkRequest(destination);
        var claim = await client.PostAsJsonAsync("/api/links", request with { CustomAlias = first });
        Assert.Equal(HttpStatusCode.Created, claim.StatusCode);
        var response = await client.PostAsJsonAsync("/api/links", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(second, (await response.Content.ReadFromJsonAsync<LinkResponse>())!.ShortCode);
        Assert.Equal(3, generator.Calls);

        var exhausted = await client.PostAsJsonAsync("/api/links", request);
        await AssertProblem(exhausted, HttpStatusCode.ServiceUnavailable);
        Assert.Equal(8, generator.Calls);
    }

    [Fact]
    public async Task Unexpected_failures_do_not_expose_exception_details()
    {
        using var client = await Client(new SequenceGenerator());
        var response = await client.PostAsJsonAsync("/api/links", new CreateLinkRequest(destination));
        await AssertProblem(response, HttpStatusCode.InternalServerError);
        Assert.DoesNotContain("private diagnostics", await response.Content.ReadAsStringAsync());
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class SequenceGenerator(params string[] codes) : IShortCodeGenerator
    {
        public int Calls { get; private set; }

        public string Generate() => codes.Length == 0
            ? throw new InvalidOperationException("private diagnostics")
            : codes[Math.Min(Calls++, codes.Length - 1)];
    }
}
