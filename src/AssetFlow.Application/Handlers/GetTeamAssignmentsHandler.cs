using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Enums;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Returns the active assignments held by the direct reports of a given
/// manager. P2.5 — pairs with <see cref="IEmployeeRepository.GetDirectReportsAsync"/>
/// (find the manager's reports) and <see cref="IAssetAssignmentRepository.GetActiveByEmployeeIdsAsync"/>
/// (fetch their active assignments in one query).
///
/// Authorization rules (P2.5 wiring — was Admin-only, now manager-of-own-team
/// OR Admin / Auditor):
///   - **Admin / Auditor** — any <c>ManagerId</c> (Auditor is read-only across
///     the whole org; Admin is full access).
///   - **Manager** — only their own team. The caller's
///     <c>IUserContext.UserId</c> must resolve to an <c>Employee</c> whose
///     <c>Id</c> matches <c>request.ManagerId</c>. Anyone else throws
///     <see cref="UnauthorizedAccessException"/> (mapped to 403 by the
///     controller's exception pipeline).
///   - **Employee / unauthenticated** — <see cref="UnauthorizedAccessException"/>
///     (controller-level <c>[Authorize]</c> returns 401 for the anonymous
///     case before the handler runs).
/// </summary>
public class GetTeamAssignmentsHandler : IRequestHandler<GetTeamAssignmentsQuery, IReadOnlyList<AssetAssignmentDto>>
{
    private readonly IUnitOfWork _uow;
    private readonly IUserContext _userContext;

    public GetTeamAssignmentsHandler(IUnitOfWork uow, IUserContext userContext)
    {
        _uow = uow;
        _userContext = userContext;
    }

    public async Task<IReadOnlyList<AssetAssignmentDto>> Handle(
        GetTeamAssignmentsQuery request, CancellationToken cancellationToken)
    {
        var roles = _userContext.Roles;
        var isPrivileged = roles.Contains(UserRole.Admin) || roles.Contains(UserRole.Auditor);

        if (!isPrivileged)
        {
            // Caller must be a Manager whose linked Employee.Id matches
            // the requested ManagerId. Anything else (Employee role,
            // Manager querying a different team, no linked Employee row)
            // is a 403.
            if (!roles.Contains(UserRole.Manager))
                throw new UnauthorizedAccessException(
                    "GetTeamAssignments requires the Manager, Admin, or Auditor role.");

            var callerUserId = _userContext.RequireUserId();
            var callerEmployee = await _uow.Employees
                .GetByUserIdAsync(callerUserId, cancellationToken);

            if (callerEmployee is null || callerEmployee.Id != request.ManagerId)
                throw new UnauthorizedAccessException(
                    "A Manager may only fetch their own team's assignments.");
        }

        var directReports = await _uow.Employees
            .GetDirectReportsAsync(request.ManagerId, cancellationToken);

        if (directReports.Count == 0)
            return Array.Empty<AssetAssignmentDto>();

        var employeeIds = directReports.Select(e => e.Id);
        var assignments = await _uow.AssetAssignments
            .GetActiveByEmployeeIdsAsync(employeeIds, cancellationToken);

        return assignments
            .Select(a => new AssetAssignmentDto(
                a.Id,
                a.AssetId,
                a.EmployeeId,
                a.AssignedByUserId,
                a.AssignedAt,
                a.ReturnedAt,
                a.ReturnedByUserId,
                a.Notes,
                a.IsActive))
            .ToList();
    }
}
