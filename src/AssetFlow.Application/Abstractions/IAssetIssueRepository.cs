using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;

namespace AssetFlow.Application.Abstractions;

public interface IAssetIssueRepository
{
    Task<AssetIssue?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetIssue>> GetByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetIssue>> GetByAssetIdAndStatusAsync(
        Guid assetId,
        AssetIssueStatus status,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetIssue>> GetAllAsync(
        AssetIssueStatus? status = null,
        CancellationToken cancellationToken = default);
    Task<int> GetOpenCountAsync(CancellationToken cancellationToken = default);
    Task AddAsync(AssetIssue issue, CancellationToken cancellationToken = default);
    void Update(AssetIssue issue);
}
