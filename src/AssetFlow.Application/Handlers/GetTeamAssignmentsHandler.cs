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
/// Authorization: caller must be an Admin (P2.5). The full
/// "Manager can only view their own team's assignments" rule lands in
/// P1.1 once ApplicationUser.EmployeeId is wired to resolve the
/// caller's Employee row.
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
        if (!_userContext.Roles.Contains(UserRole.Admin))
            throw new UnauthorizedAccessException(
                "GetTeamAssignments requires the Admin role until P1.1 wires user-employee linking.");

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
