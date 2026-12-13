using System.Text.Json.Serialization;

namespace Shortify.BLL.DTOs;

public sealed record LinkQuery(
    int Page = 1,
    int PageSize = 10,
    string? Search = null,
    string? Status = null,
    string SortBy = "createdAt",
    string SortOrder = "desc");

public sealed record LinkPage(IReadOnlyList<LinkResponse> Items, int Page, int PageSize, int TotalCount);

// JSON invokes an init accessor even for explicit null, but skips omitted properties.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateLinkRequest
{
    [JsonIgnore] public bool HasOriginalUrl { get; private set; }
    [JsonIgnore] public bool HasTitle { get; private set; }
    [JsonIgnore] public bool HasExpiresAt { get; private set; }
    [JsonIgnore] public bool HasIsActive { get; private set; }

    public string? OriginalUrl { get; init { field = value; HasOriginalUrl = true; } }
    public string? Title { get; init { field = value; HasTitle = true; } }
    public DateTimeOffset? ExpiresAt { get; init { field = value; HasExpiresAt = true; } }
    public bool? IsActive { get; init { field = value; HasIsActive = true; } }
}
