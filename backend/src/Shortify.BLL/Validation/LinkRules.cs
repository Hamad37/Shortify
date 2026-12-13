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

    private static void ValidateUrl(string? url, Uri publicBase)
    {
        if (!IsHttpUrl(url))
            throw new ValidationException("Provide an absolute HTTP or HTTPS URL without credentials (maximum 2048 characters).");

        var destination = new Uri(url!);
        if (publicBase.IsBaseOf(destination))
            throw new ValidationException("The destination cannot point back to Shortify.");
    }

    public static void ValidateQuery(LinkQuery query)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100 ||
            (long)(query.Page - 1) * query.PageSize > int.MaxValue)
            throw new ValidationException("Use a positive page and a page size between 1 and 100 within the supported range.");
        if (query.Status is not (null or "active" or "disabled" or "expired"))
            throw new ValidationException("Status must be active, disabled or expired.");
        if (query.SortBy is not ("createdAt" or "clickCount") || query.SortOrder is not ("asc" or "desc"))
            throw new ValidationException("Sort by createdAt or clickCount using asc or desc.");
    }

    public static void ValidateUpdate(UpdateLinkRequest request, Uri publicBase, DateTimeOffset now)
    {
        if (!request.HasOriginalUrl && !request.HasTitle && !request.HasExpiresAt && !request.HasIsActive)
            throw new ValidationException("Supply at least one editable field.");
        if (request.HasIsActive && request.IsActive == null)
            throw new ValidationException("IsActive must be true or false.");
        if (request.HasOriginalUrl)
            ValidateUrl(request.OriginalUrl, publicBase);
        ValidateMetadata(request.Title, request.ExpiresAt, now);
    }

    public static void Validate(CreateLinkRequest request, Uri publicBase, DateTimeOffset now)
    {
        ValidateUrl(request.OriginalUrl, publicBase);
        ValidateMetadata(request.Title, request.ExpiresAt, now);

        if (request.CustomAlias is { } alias && !IsAvailableRoute(alias))
            throw new ValidationException("Choose a non-reserved alias with 3–30 ASCII letters, digits, hyphens or underscores.");

    }

    private static void ValidateMetadata(string? title, DateTimeOffset? expiresAt, DateTimeOffset now)
    {
        if (expiresAt <= now)
            throw new ValidationException("Expiration must be in the future.");

        if (title?.Length > 150)
            throw new ValidationException("Title must be at most 150 characters.");
    }
}
