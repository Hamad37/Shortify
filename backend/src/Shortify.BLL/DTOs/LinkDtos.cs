namespace Shortify.BLL.DTOs;

public sealed record CreateLinkRequest(
    string? OriginalUrl,
    string? CustomAlias = null,
    DateTimeOffset? ExpiresAt = null,
    string? Title = null);

public sealed record LinkResponse(
    long Id,
    string OriginalUrl,
    string ShortCode,
    string ShortUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    string? Title,
    bool IsActive = true,
    string Status = "active",
    long ClickCount = 0,
    DateTimeOffset? UpdatedAt = null);
