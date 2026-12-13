namespace Shortify.DAL.Entities;

public sealed class ClickEvent
{
    public long Id { get; set; }
    public long ShortLinkId { get; set; }
    public ShortLink ShortLink { get; set; } = null!;
    public DateTimeOffset ClickedAt { get; set; }
}
