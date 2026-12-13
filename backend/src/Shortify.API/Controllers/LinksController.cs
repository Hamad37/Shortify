using Microsoft.AspNetCore.Mvc;
using Shortify.BLL.DTOs;
using Shortify.BLL.Services;

namespace Shortify.API.Controllers;

[ApiController]
[Route("api/links")]
public sealed class LinksController(ILinkService links) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<LinkResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LinkResponse>> Create(CreateLinkRequest request, CancellationToken cancellationToken)
    {
        var link = await links.CreateAsync(request, cancellationToken);
        return Created(link.ShortUrl, link);
    }
}
