using System.ComponentModel.DataAnnotations;
using Shortify.BLL.DTOs;

namespace Shortify.BLL.Validation;

public static class LinkRules
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "api", "health", "openapi", "swagger", "dashboard", "links", "analytics",
        "assets", "login", "logout", "register", "admin", "expired", "auth"
    };

    public static bool IsAvailableRoute(string code) =>
        code.Length is >= 3 and <= 30 &&
        code.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') &&
        !Reserved.Contains(code);

    public static bool IsHttpUrl(string? url) =>
        url is { Length: > 0 and <= 2048 } &&
        !url.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c == '\\') &&
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme is "http" or "https" &&
        uri.Host.Length > 0 && uri.UserInfo.Length == 0 &&
        uri.IsWellFormedOriginalString();

    public static void Validate(CreateLinkRequest request, Uri publicBase, DateTimeOffset now)
    {
        if (!IsHttpUrl(request.OriginalUrl))
            throw new ValidationException("Provide an absolute HTTP or HTTPS URL without credentials (maximum 2048 characters).");

        var destination = new Uri(request.OriginalUrl!);
        if (publicBase.IsBaseOf(destination))
            throw new ValidationException("The destination cannot point back to Shortify.");

        if (request.CustomAlias is { } alias && !IsAvailableRoute(alias))
            throw new ValidationException("Choose a non-reserved alias with 3–30 ASCII letters, digits, hyphens or underscores.");

        if (request.ExpiresAt <= now)
            throw new ValidationException("Expiration must be in the future.");

        if (request.Title?.Length > 150)
            throw new ValidationException("Title must be at most 150 characters.");
    }
}
