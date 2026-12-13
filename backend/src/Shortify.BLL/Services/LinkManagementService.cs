using Microsoft.EntityFrameworkCore;
using Shortify.BLL.DTOs;
using Shortify.BLL.Validation;
using Shortify.DAL;
using Shortify.DAL.Entities;

namespace Shortify.BLL.Services;

public sealed class LinkManagementService(AppDbContext db, CurrentUser user, TimeProvider clock, Uri publicBase)
    : ILinkManagementService
{
    private IQueryable<ShortLink> Links => db.ShortLinks.Where(link => link.UserId == user.RequiredId && link.DeletedAt == null);

    public async Task<LinkPage> ListAsync(LinkQuery query, CancellationToken cancellationToken)
    {
        LinkRules.ValidateQuery(query);
        var now = clock.GetUtcNow();
        var links = Links;
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            links = links.Where(link => (link.Title != null && link.Title.Contains(term))
                || link.OriginalUrl.Contains(term) || link.ShortCode.Contains(term));
        }

        links = query.Status switch
        {
            "expired" => links.Where(link => link.ExpiresAt <= now),
            "disabled" => links.Where(link => !link.IsActive && (link.ExpiresAt == null || link.ExpiresAt > now)),
            "active" => links.Where(link => link.IsActive && (link.ExpiresAt == null || link.ExpiresAt > now)),
            _ => links
        };

        var total = await links.CountAsync(cancellationToken);
        var offset = (query.Page - 1) * query.PageSize;
        if (offset >= total)
            return new LinkPage([], query.Page, query.PageSize, total);

        var ordered = (query.SortBy, query.SortOrder) switch
        {
            ("clickCount", "asc") => links.OrderBy(link => link.ClickEvents.LongCount()),
            ("clickCount", "desc") => links.OrderByDescending(link => link.ClickEvents.LongCount()),
            ("createdAt", "asc") => links.OrderBy(link => link.CreatedAt),
            _ => links.OrderByDescending(link => link.CreatedAt)
        };

        var page = ordered.ThenByDescending(link => link.Id)
            .Skip(offset).Take(query.PageSize);
        var items = await Project(page, now).ToListAsync(cancellationToken);
        return new LinkPage(items, query.Page, query.PageSize, total);
    }

    public async Task<LinkResponse> GetAsync(long id, CancellationToken cancellationToken) =>
        await Project(Links.Where(link => link.Id == id), clock.GetUtcNow())
            .SingleOrDefaultAsync(cancellationToken) ?? throw new LinkNotFoundException();

    public async Task<LinkResponse> UpdateAsync(long id, UpdateLinkRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        LinkRules.ValidateUpdate(request, publicBase, now);
        var link = await FindAsync(id, cancellationToken);

        if (request.HasOriginalUrl) link.OriginalUrl = request.OriginalUrl!;
        if (request.HasTitle) link.Title = request.Title;
        if (request.HasExpiresAt) link.ExpiresAt = request.ExpiresAt?.ToUniversalTime();
        if (request.IsActive is bool active) link.IsActive = active;
        link.UpdatedAt = now;

        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken)
    {
        var link = await FindAsync(id, cancellationToken);
        link.DeletedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<ShortLink> FindAsync(long id, CancellationToken cancellationToken) =>
        await Links.SingleOrDefaultAsync(link => link.Id == id, cancellationToken)
            ?? throw new LinkNotFoundException();

    private IQueryable<LinkResponse> Project(IQueryable<ShortLink> links, DateTimeOffset now)
    {
        var prefix = publicBase.AbsoluteUri;
        return links.Select(link => new LinkResponse(
            link.Id, link.OriginalUrl, link.ShortCode, prefix + link.ShortCode,
            link.CreatedAt, link.ExpiresAt, link.Title, link.IsActive,
            link.ExpiresAt <= now ? "expired" : link.IsActive ? "active" : "disabled",
            link.ClickEvents.LongCount(), link.UpdatedAt));
    }
}
