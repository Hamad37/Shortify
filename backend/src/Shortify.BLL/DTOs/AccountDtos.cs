using System.ComponentModel.DataAnnotations;

namespace Shortify.BLL.DTOs;

public sealed class Credentials
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MaxLength(256)]
    public required string Password { get; init; }
}

public sealed record AccountResponse(string Email);
