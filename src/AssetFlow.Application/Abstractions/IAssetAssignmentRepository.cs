using AssetFlow.Domain.Entities;

namespace AssetFlow.Application.Abstractions;

public interface IAssetAssignmentRepository
{
    Task<AssetAssignment?> GetActiveByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetAssignment>> GetByAssetIdAsync(Guid assetId, CancellationToken cancellationToken = default);
    Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Returns the active (<c>ReturnedAt == null</c>) assignments held
    /// by any employee in <paramref name="employeeIds"/>. P2.5: powers
    /// <c>GetTeamAssignmentsHandler</c> — given a manager's direct
    /// reports, fetch every active assignment they hold in one query.
    /// </summary>
    Task<IReadOnlyList<AssetAssignment>> GetActiveByEmployeeIdsAsync(IEnumerable<Guid> employeeIds, CancellationToken cancellationToken = default);
    Task AddAsync(AssetAssignment assignment, CancellationToken cancellationToken = default);
    void Update(AssetAssignment assignment);
}
