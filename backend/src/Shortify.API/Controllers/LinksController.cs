using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shortify.BLL.DTOs;
using Shortify.BLL.Services;

namespace Shortify.API.Controllers;

[ApiController]
[Authorize]
[Route("api/links")]
[EnableRateLimiting("Management")]
public sealed class LinksController(ILinkService links, ILinkManagementService management) : ControllerBase
{
    [HttpGet]
    public Task<LinkPage> List([FromQuery] LinkQuery query, CancellationToken cancellationToken) =>
        management.ListAsync(query, cancellationToken);

    [HttpGet("{id:long}")]
    public Task<LinkResponse> Get(long id, CancellationToken cancellationToken) =>
        management.GetAsync(id, cancellationToken);

    [HttpPatch("{id:long}")]
    public Task<LinkResponse> Update(long id, UpdateLinkRequest request, CancellationToken cancellationToken) =>
        management.UpdateAsync(id, request, cancellationToken);

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await management.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost]
    [EnableRateLimiting("Creation")]
    [ProducesResponseType<LinkResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LinkResponse>> Create(CreateLinkRequest request, CancellationToken cancellationToken)
    {
        var link = await links.CreateAsync(request, cancellationToken);
        return Created(link.ShortUrl, link);
    }
}
