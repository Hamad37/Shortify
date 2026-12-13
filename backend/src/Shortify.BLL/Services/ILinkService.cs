using Shortify.BLL.DTOs;

namespace Shortify.BLL.Services;

public interface ILinkService
{
    Task<LinkResponse> CreateAsync(CreateLinkRequest request, CancellationToken cancellationToken);
    Task<string> ResolveAsync(string shortCode, CancellationToken cancellationToken);
}

public sealed class AliasConflictException : Exception;
public sealed class CodeGenerationException : Exception;
public sealed class LinkNotFoundException : Exception;
public sealed class LinkExpiredException : Exception;
