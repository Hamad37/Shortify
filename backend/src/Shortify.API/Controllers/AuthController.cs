using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shortify.BLL.DTOs;
using Shortify.BLL.Services;

namespace Shortify.API.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(AccountService accounts, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf")]
    public IActionResult Csrf() =>
        Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost("register")]
    [EnableRateLimiting("Authentication")]
    public async Task<IActionResult> Register(Credentials request) =>
        Created("/api/auth/me", await accounts.RegisterAsync(request));

    [HttpPost("login")]
    [EnableRateLimiting("Authentication")]
    public async Task<IActionResult> Login(Credentials request) =>
        await accounts.LoginAsync(request) is { } account ? Ok(account) : Unauthorized();

    [Authorize]
    [HttpGet("me")]
    public AccountResponse Me() => new(User.Identity!.Name!);

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await accounts.LogoutAsync();
        return NoContent();
    }
}
