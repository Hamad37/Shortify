namespace Shortify.DAL.Entities;

public sealed class ShortLink
{
    public long Id { get; set; }
    public string? UserId { get; set; }
    public required string OriginalUrl { get; set; }
    public required string ShortCode { get; set; }
    public string? Title { get; set; }
    public bool IsCustomAlias { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public ICollection<ClickEvent> ClickEvents { get; } = new List<ClickEvent>();
}
