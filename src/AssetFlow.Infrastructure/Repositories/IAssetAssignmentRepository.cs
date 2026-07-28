using AssetFlow.Domain.Entities;

namespace AssetFlow.Infrastructure.Repositories;

public interface IAssetAssignmentRepository
{
    Task<AssetAssignment?> GetActiveByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetAssignment>> GetByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default);
    Task<AssetAssignment?> GetActiveByEmployeeIdAsync(Guid employeeId, CancellationToken cancellationToken = default);
    Task AddAsync(AssetAssignment assignment, CancellationToken cancellationToken = default);
    void Update(AssetAssignment assignment);
}
