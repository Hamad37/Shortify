using System.ComponentModel.DataAnnotations;
using Shortify.BLL.DTOs;

namespace Shortify.BLL.Services;

public sealed class AnalyticsWindow
{
    public DateTimeOffset Start { get; }
    public DateTimeOffset AsOf { get; }
    public int Days { get; }

    public AnalyticsWindow(DateTimeOffset now, int days)
    {
        if (days is not (7 or 30 or 90))
            throw new ValidationException("Choose a range of 7, 30 or 90 days.");

        Days = days;
        AsOf = now.ToUniversalTime();
        Start = new DateTimeOffset(AsOf.UtcDateTime.Date.AddDays(1 - days));
    }

    public DailyClicks[] FillDays(IReadOnlyDictionary<DateTime, long> counts) =>
        Enumerable.Range(0, Days)
            .Select(index => Start.UtcDateTime.AddDays(index))
            .Select(day => new DailyClicks(DateOnly.FromDateTime(day), counts.GetValueOrDefault(day)))
            .ToArray();
}
