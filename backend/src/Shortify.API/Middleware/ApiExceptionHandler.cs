using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Diagnostics;
using Shortify.BLL.Services;

namespace Shortify.API.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            ValidationException validation => (400, validation.Message),
            AliasConflictException => (409, "This alias is already taken."),
            LinkNotFoundException => (404, "Link not found."),
            LinkExpiredException => (410, "This link has expired."),
            CodeGenerationException => (503, "Unable to allocate a short code. Try again."),
            _ => (500, "An unexpected error occurred.")
        };

        if (status == 500)
            logger.LogError(exception, "Unhandled request failure");

        context.Response.Headers.CacheControl = "no-store";
        await Results.Problem(statusCode: status, title: title).ExecuteAsync(context);
        return true;
    }
}
