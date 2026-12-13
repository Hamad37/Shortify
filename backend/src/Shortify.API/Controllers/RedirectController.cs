using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shortify.BLL.Services;

namespace Shortify.API.Controllers;

[ApiController]
public sealed class RedirectController(ILinkService links) : ControllerBase
{
    [HttpGet("/{shortCode}")]
    [EnableRateLimiting("Redirect")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status410Gone)]
    public async Task<IActionResult> Follow(string shortCode, CancellationToken cancellationToken)
    {
        var destination = await links.ResolveAsync(shortCode, cancellationToken);
        return Redirect(destination);
    }
}
