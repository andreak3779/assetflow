using AssetFlow.Domain.Entities;

namespace AssetFlow.Infrastructure.Repositories;

public interface IAssetIssueRepository
{
    Task<AssetIssue?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetIssue>> GetByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default);
    Task AddAsync(AssetIssue issue, CancellationToken cancellationToken = default);
    void Update(AssetIssue issue);
}
