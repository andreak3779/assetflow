using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Enums;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// P3.2: role-scoped dashboard summary. Aggregates asset counts by
/// status (via <c>IAssetRepository.GetCountByStatusAsync</c>), open
/// issue count (via <c>IAssetIssueRepository.GetActiveCountAsync</c>)
/// and active assignment count (via
/// <c>IAssetAssignmentRepository.GetActiveCountAsync</c>) — all
/// SQL-side, no row materialisation for the unscoped path.
///
/// Role rules (matches the plan's "role-scoped summary stats" line in
/// the endpoint table):
///   - Admin / Auditor — counts across the whole org. Scope = "all".
///   - Manager — counts filtered to their direct reports' footprint
///     (their active assignments, their reported issues, the assets
///     assigned to them). Scope = "team".
///   - Employee — counts filtered to themselves (own active
///     assignments, own reported issues, assets assigned to them).
///     Scope = "self".
///   - Authenticated but no <c>ApplicationUser.EmployeeId</c> link
///     (rare; e.g. an Auditor who isn't an employee) — counts of zero
///     with Scope = "unknown". The UI renders an error state rather
///     than a 500.
///
/// <para>
/// Asset-status semantics differ by scope, by design:
/// <c>scope = "all"</c> counts every asset in the org, while
/// <c>scope = "team"</c> / <c>scope = "self"</c> count only the assets
/// the scope currently <em>holds</em> (an active, unreturned
/// assignment). A returned asset is back in inventory and is not
/// attributable to any scope, so scoped views show
/// <c>AvailableAssets = 0</c> — the honest answer, since unscoped
/// inventory isn't owned by a team. Each card reports its own status
/// rather than reusing a shared total.
/// </para>
/// </summary>
public class GetDashboardSummaryHandler : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IUserContext _userContext;

    public GetDashboardSummaryHandler(IUnitOfWork uow, IUserContext userContext)
    {
        _uow = uow;
        _userContext = userContext;
    }

    public async Task<DashboardSummaryDto> Handle(
        GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var roles = _userContext.Roles;
        var isUnscoped = roles.Contains(UserRole.Admin) || roles.Contains(UserRole.Auditor);

        // Resolve the caller's Employee row once (Identity user id ->
        // ApplicationUser.EmployeeId -> Employee.Id). Anonymous callers
        // should never reach the handler — [Authorize] on the controller
        // returns 401 first — but if they do, treat them as unscoped so
        // we don't leak "you're not logged in" through the dashboard.
        var callerEmployee = string.IsNullOrEmpty(_userContext.UserId)
            ? null
            : await _uow.Employees.GetByUserIdAsync(_userContext.UserId, cancellationToken);

        // Determine scope.
        string scope;
        IReadOnlyCollection<Guid> scopedEmployeeIds;
        if (isUnscoped)
        {
            scope = "all";
            scopedEmployeeIds = Array.Empty<Guid>();
        }
        else if (callerEmployee is not null && roles.Contains(UserRole.Manager))
        {
            scope = "team";
            var reports = await _uow.Employees
                .GetDirectReportsAsync(callerEmployee.Id, cancellationToken);
            // Manager sees their own + their reports' footprint.
            scopedEmployeeIds = reports.Select(e => e.Id).Append(callerEmployee.Id).ToList();
        }
        else if (callerEmployee is not null && roles.Contains(UserRole.Employee))
        {
            scope = "self";
            scopedEmployeeIds = new[] { callerEmployee.Id };
        }
        else
        {
            // Authenticated but no resolvable Employee link (or unusual role
            // mix that doesn't match the above). Render zeros with a
            // distinct scope so the UI can show an actionable message
            // instead of "no data".
            scope = "unknown";
            scopedEmployeeIds = Array.Empty<Guid>();
        }

        // Asset counts. Unscoped path uses the precomputed per-status map
        // (single round-trip fan-out via Task.WhenAll in the repo).
        // Scoped paths filter by assignment to one of the scoped employees.
        if (isUnscoped)
        {
            var byStatus = await _uow.Assets.GetCountByStatusAsync(cancellationToken);
            var activeIssues = await _uow.AssetIssues.GetActiveCountAsync(cancellationToken);
            var activeAssignments = await _uow.AssetAssignments.GetActiveCountAsync(cancellationToken);

            return new DashboardSummaryDto(
                TotalAssets: byStatus.Values.Sum(),
                AvailableAssets: byStatus.GetValueOrDefault(AssetStatus.Available),
                AssignedAssets: byStatus.GetValueOrDefault(AssetStatus.Assigned),
                UnderMaintenanceAssets: byStatus.GetValueOrDefault(AssetStatus.UnderMaintenance),
                ActiveIssues: activeIssues,
                ActiveAssignments: activeAssignments,
                Scope: scope);
        }
        else if (scope == "unknown")
        {
            // Authenticated but unresolvable — render zeros rather than
            // leak org-wide counts to an unlinked caller. The UI uses
            // Scope = "unknown" to show an actionable error state.
            return new DashboardSummaryDto(
                TotalAssets: 0,
                AvailableAssets: 0,
                AssignedAssets: 0,
                UnderMaintenanceAssets: 0,
                ActiveIssues: 0,
                ActiveAssignments: 0,
                Scope: scope);
        }
        else
        {
            // Scoped path: aggregate by walking the scoped employees.
            // Each scoped employee's stats are derived from the same
            // repo methods; we call the per-employee fan-out pattern
            // (P0.0.7 / P3.1.c) by hand. The volumes here are tiny
            // (1 employee for "self", a handful for "team") so
            // per-employee fan-out is fine.
            //
            // The asset cards come from a per-status breakdown of the
            // assets the scope currently holds, so each card reports its
            // own truth. (Previously all four cards reused the single
            // "distinct assets held" number, which reported an assigned
            // asset as Available as well as Assigned — a double count.)
            var byStatus = await _uow.Assets
                .GetCountByStatusForAssignedAssetsAsync(scopedEmployeeIds, cancellationToken);
            var scopedActiveIssues = await _uow.AssetIssues
                .GetActiveCountByReporterIdsAsync(scopedEmployeeIds, cancellationToken);
            var scopedActiveAssignmentsCount =
                await CountActiveAssignmentsForEmployeesAsync(scopedEmployeeIds, cancellationToken);

            return new DashboardSummaryDto(
                TotalAssets: byStatus.Values.Sum(),
                AvailableAssets: byStatus.GetValueOrDefault(AssetStatus.Available),
                AssignedAssets: byStatus.GetValueOrDefault(AssetStatus.Assigned),
                UnderMaintenanceAssets: byStatus.GetValueOrDefault(AssetStatus.UnderMaintenance),
                ActiveIssues: scopedActiveIssues,
                ActiveAssignments: scopedActiveAssignmentsCount,
                Scope: scope);
        }
    }

    /// <summary>
    /// Counts active assignments held by any employee in
    /// <paramref name="employeeIds"/>. Duplicates the
    /// <c>GetActiveCountsByEmployeeIdsAsync</c> shape but reduces to a
    /// single sum (we don't need the per-employee map for the
    /// dashboard).
    /// </summary>
    private async Task<int> CountActiveAssignmentsForEmployeesAsync(
        IReadOnlyCollection<Guid> employeeIds, CancellationToken cancellationToken)
    {
        if (employeeIds.Count == 0) return 0;
        var map = await _uow.AssetAssignments
            .GetActiveCountsByEmployeeIdsAsync(employeeIds, cancellationToken);
        return map.Values.Sum();
    }
}