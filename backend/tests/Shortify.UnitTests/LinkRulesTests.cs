using System.ComponentModel.DataAnnotations;
using Shortify.BLL.DTOs;
using Shortify.BLL.Services;
using Shortify.BLL.Validation;

namespace Shortify.UnitTests;

public class LinkRulesTests
{
    [Theory]
    [InlineData("http://example.org")]
    [InlineData("https://example.org:8080/a%20b?q=value#section")]
    [InlineData("https://[::1]/")]
    public void Accepts_absolute_web_urls(string url) => Assert.True(LinkRules.IsHttpUrl(url));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("example.org")]
    [InlineData("//example.org")]
    [InlineData("/relative")]
    [InlineData("https://")]
    [InlineData("https://example.org/a b")]
    [InlineData("https://example.org/%zz")]
    [InlineData("http://user:pass@example.org")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///C:/example")]
    [InlineData("ftp://example.org")]
    [InlineData("https://example.org/\r\nLocation:other")]
    public void Rejects_unsafe_or_malformed_urls(string? url) => Assert.False(LinkRules.IsHttpUrl(url));

    [Theory]
    [InlineData("a_B-1", true)]
    [InlineData("AbC", true)]
    [InlineData("a", false)]
    [InlineData("ab", false)]
    [InlineData("", false)]
    [InlineData("a.b", false)]
    [InlineData("a/b", false)]
    [InlineData("foo bar", false)]
    [InlineData("héllo", false)]
    [InlineData("API", false)]
    [InlineData("HeAlTh", false)]
    [InlineData("OPENAPI", false)]
    [InlineData("dashboard", false)]
    public void Checks_route_syntax_and_reserved_names(string code, bool valid) =>
        Assert.Equal(valid, LinkRules.IsAvailableRoute(code));

    [Fact]
    public void Enforces_database_field_limits()
    {
        Assert.True(LinkRules.IsAvailableRoute(new string('a', 30)));
        Assert.False(LinkRules.IsAvailableRoute(new string('a', 31)));
        Assert.False(LinkRules.IsHttpUrl("https://example.org/" + new string('x', 2048)));
        Assert.Throws<ValidationException>(() => LinkRules.Validate(
            new CreateLinkRequest("https://example.org", Title: new string('x', 151)),
            new Uri("https://short.test/"), DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void Generator_returns_seven_base62_characters()
    {
        var generator = new ShortCodeGenerator();
        for (var i = 0; i < 100; i++)
            Assert.Matches("^[a-zA-Z0-9]{7}$", generator.Generate());
    }
}
