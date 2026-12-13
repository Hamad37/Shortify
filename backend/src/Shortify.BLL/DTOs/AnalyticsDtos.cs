namespace Shortify.BLL.DTOs;

public sealed record DailyClicks(DateOnly Date, long Clicks);
public sealed record TopLink(long Id, string ShortCode, string? Title, long Clicks);

public sealed record AnalyticsResponse(
    long TotalClicks,
    long ClicksToday,
    IReadOnlyList<DailyClicks> DailyClicks,
    IReadOnlyList<TopLink> TopLinks,
    LinkResponse? Link);
