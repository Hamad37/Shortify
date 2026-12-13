using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shortify.BLL.DTOs;
using Shortify.BLL.Validation;
using Shortify.DAL;
using Shortify.DAL.Entities;

namespace Shortify.BLL.Services;

public sealed class LinkService(
    AppDbContext db,
    CurrentUser user,
    IShortCodeGenerator generator,
    TimeProvider clock,
    Uri publicBase,
    ILogger<LinkService> logger) : ILinkService
{
    private const int MaxAttempts = 5;

    public async Task<LinkResponse> CreateAsync(CreateLinkRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        LinkRules.Validate(request, publicBase, now);

        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var code = request.CustomAlias ?? generator.Generate();
            if (!LinkRules.IsAvailableRoute(code))
                continue;

            var link = new ShortLink
            {
                UserId = user.RequiredId,
                ShortCode = code,
                OriginalUrl = request.OriginalUrl!,
                Title = request.Title,
                IsCustomAlias = request.CustomAlias != null,
                CreatedAt = now,
                ExpiresAt = request.ExpiresAt?.ToUniversalTime()
            };

            db.ShortLinks.Add(link);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return new LinkResponse(link.Id, link.OriginalUrl, code, new Uri(publicBase, code).AbsoluteUri,
                    link.CreatedAt, link.ExpiresAt, link.Title);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 } sql &&
                sql.Message.Contains("IX_ShortLinks_ShortCode", StringComparison.Ordinal))
            {
                // A failed insert stays Added and would otherwise be retried on the next save.
                db.Entry(link).State = EntityState.Detached;
                if (link.IsCustomAlias)
                    throw new AliasConflictException();
            }
        }

        throw new CodeGenerationException();
    }

    public async Task<string> ResolveAsync(string shortCode, CancellationToken cancellationToken)
    {
        if (!LinkRules.IsAvailableRoute(shortCode))
            throw new LinkNotFoundException();

        var link = await db.ShortLinks
            .Where(row => row.ShortCode == shortCode && row.IsActive && row.DeletedAt == null)
            .Select(row => new { row.Id, row.OriginalUrl, row.ExpiresAt })
            .SingleOrDefaultAsync(cancellationToken) ?? throw new LinkNotFoundException();

        var now = clock.GetUtcNow();
        if (link.ExpiresAt <= now)
            throw new LinkExpiredException();

        db.ClickEvents.Add(new ClickEvent { ShortLinkId = link.Id, ClickedAt = now });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Unable to record click for link {LinkId}", link.Id);
        }

        // HTTP Location headers require an ASCII host and escaped path.
        if (link.OriginalUrl.All(char.IsAscii))
            return link.OriginalUrl;

        var uri = new Uri(link.OriginalUrl);
        return new UriBuilder(uri) { Host = uri.IdnHost }.Uri.AbsoluteUri;
    }
}
