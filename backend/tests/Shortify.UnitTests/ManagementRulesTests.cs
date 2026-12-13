using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Shortify.BLL.DTOs;
using Shortify.BLL.Validation;

namespace Shortify.UnitTests;

public class ManagementRulesTests
{
    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 101)]
    [InlineData(1, 0)]
    [InlineData(int.MaxValue, 100)]
    public void Rejects_invalid_paging(int page, int size) =>
        Assert.Throws<ValidationException>(() => LinkRules.ValidateQuery(new LinkQuery(page, size)));

    [Fact]
    public void Patch_distinguishes_null_from_omitted()
    {
        var patch = JsonSerializer.Deserialize<UpdateLinkRequest>("""{"ExpiresAt":null,"IsActive":false}""")!;
        Assert.True(patch.HasExpiresAt);
        Assert.Null(patch.ExpiresAt);
        Assert.False(patch.HasTitle);
        Assert.False(patch.HasOriginalUrl);
        Assert.True(patch.HasIsActive);
        Assert.False(patch.IsActive);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"IsActive":null}""")]
    [InlineData("""{"OriginalUrl":null}""")]
    [InlineData("""{"OriginalUrl":"ftp://example.org"}""")]
    [InlineData("""{"OriginalUrl":"https://short.test/foo"}""")]
    [InlineData("""{"ExpiresAt":"1970-01-01T00:00:00Z"}""")]
    public void Rejects_invalid_updates(string json)
    {
        var patch = JsonSerializer.Deserialize<UpdateLinkRequest>(json)!;
        Assert.Throws<ValidationException>(() =>
            LinkRules.ValidateUpdate(patch, new Uri("https://short.test/"), DateTimeOffset.UnixEpoch));
    }
}
