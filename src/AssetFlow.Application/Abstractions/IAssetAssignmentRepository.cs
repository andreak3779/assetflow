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
    /// <summary>
    /// P3.1.c: for each employee id, count their currently-active
    /// assignments. Returns <c>employeeId → activeCount</c> (employees
    /// with zero active assignments are absent from the map; callers
    /// should default missing keys to 0). One Count query per id —
    /// Cosmos does not translate GroupBy across partitions.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> GetActiveCountsByEmployeeIdsAsync(
        IEnumerable<Guid> employeeIds, CancellationToken cancellationToken = default);
    Task AddAsync(AssetAssignment assignment, CancellationToken cancellationToken = default);
    void Update(AssetAssignment assignment);
}
