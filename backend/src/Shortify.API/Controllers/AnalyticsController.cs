using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shortify.BLL.DTOs;
using Shortify.BLL.Services;

namespace Shortify.API.Controllers;

[ApiController]
[Authorize]
[EnableRateLimiting("Management")]
public sealed class AnalyticsController(IAnalyticsService analytics) : ControllerBase
{
    [HttpGet("/api/analytics/overview")]
    public Task<AnalyticsResponse> Overview(CancellationToken cancellationToken, [FromQuery] int days = 7) =>
        analytics.GetAsync(null, days, cancellationToken);

    [HttpGet("/api/links/{id:long}/analytics")]
    public Task<AnalyticsResponse> ForLink(long id, CancellationToken cancellationToken, [FromQuery] int days = 7) =>
        analytics.GetAsync(id, days, cancellationToken);
}
