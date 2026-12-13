using System.ComponentModel.DataAnnotations;
using Shortify.BLL.Services;

namespace Shortify.UnitTests;

public class AnalyticsWindowTests
{
    [Theory]
    [InlineData(7)]
    [InlineData(30)]
    [InlineData(90)]
    public void Uses_utc_calendar_days_and_fills_missing_dates(int days)
    {
        var local = new DateTimeOffset(2028, 3, 1, 1, 0, 0, TimeSpan.FromHours(3));
        var window = new AnalyticsWindow(local, days);
        var today = new DateTime(2028, 2, 29, 0, 0, 0, DateTimeKind.Utc);
        var series = window.FillDays(new Dictionary<DateTime, long> { [today] = 3 });

        Assert.Equal(days, series.Length);
        Assert.Equal(today.AddDays(1 - days), window.Start.UtcDateTime);
        Assert.Equal(new DateOnly(2028, 2, 29), series[^1].Date);
        Assert.Equal(3, series[^1].Clicks);
        Assert.All(series[..^1], day => Assert.Equal(0, day.Clicks));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(91)]
    public void Rejects_unsupported_ranges(int days) =>
        Assert.Throws<ValidationException>(() => new AnalyticsWindow(DateTimeOffset.UnixEpoch, days));
}
