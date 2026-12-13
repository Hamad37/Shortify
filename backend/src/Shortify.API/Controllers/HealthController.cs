using Microsoft.AspNetCore.Mvc;

namespace Shortify.API.Controllers;

[ApiController]
[Route("health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public HealthResponse Get() => new("Healthy");
}

public sealed record HealthResponse(string Status);
