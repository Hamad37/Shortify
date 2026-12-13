using Shortify.BLL.DTOs;

namespace Shortify.BLL.Services;

public interface ILinkManagementService
{
    Task<LinkPage> ListAsync(LinkQuery query, CancellationToken cancellationToken);
    Task<LinkResponse> GetAsync(long id, CancellationToken cancellationToken);
    Task<LinkResponse> UpdateAsync(long id, UpdateLinkRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(long id, CancellationToken cancellationToken);
}
