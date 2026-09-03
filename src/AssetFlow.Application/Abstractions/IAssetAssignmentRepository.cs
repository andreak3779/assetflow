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

    /// <summary>
    /// P3.4 / C7: active assignments for a single employee. Backed by
    /// the same Cosmos-friendly <c>ReturnedAt == null</c> filter as
    /// <see cref="GetActiveByEmployeeIdsAsync"/>; we expose the
    /// single-employee shape so <c>GET /api/assignments/my</c> doesn't
    /// have to round-trip a list-shaped call when the caller is one
    /// employee.
    /// </summary>
    Task<IReadOnlyList<AssetAssignment>> GetActiveByEmployeeIdAsync(
        Guid employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// P3.4 / C7: every active assignment across the whole org.
    /// Admin / Auditor-only endpoint (<c>GET /api/assignments</c>);
    /// the controller-level policy enforces the role gate, the handler
    /// just returns the data.
    /// </summary>
    Task<IReadOnlyList<AssetAssignment>> GetAllActiveAsync(
        CancellationToken cancellationToken = default);

    Task AddAsync(AssetAssignment assignment, CancellationToken cancellationToken = default);
    void Update(AssetAssignment assignment);
}
