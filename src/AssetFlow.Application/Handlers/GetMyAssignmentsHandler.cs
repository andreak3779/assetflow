using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// P3.4 / C7: returns the caller's currently-active assignments.
/// Resolves <see cref="IUserContext.UserId"/> through the Identity
/// <c>ApplicationUser.EmployeeId</c> -> <c>Employee.Id</c> bridge
/// (see <see cref="IEmployeeRepository.GetByUserIdAsync"/>) and
/// queries <see cref="IAssetAssignmentRepository.GetActiveByEmployeeIdAsync"/>.
///
/// Anonymous callers must never reach this handler — the controller
/// uses <c>[Authorize(Policy = AuthorizationPolicies.Authenticated)]</c>.
/// If they ever do, <see cref="IUserContext.RequireUserId"/> throws
/// <see cref="UnauthorizedAccessException"/> (mapped to 403 by the
/// global exception middleware).
/// </summary>
public class GetMyAssignmentsHandler : IRequestHandler<GetMyAssignmentsQuery, IReadOnlyList<AssetAssignmentDto>>
{
    private readonly IUnitOfWork _uow;
    private readonly IUserContext _userContext;

    public GetMyAssignmentsHandler(IUnitOfWork uow, IUserContext userContext)
    {
        _uow = uow;
        _userContext = userContext;
    }

    public async Task<IReadOnlyList<AssetAssignmentDto>> Handle(
        GetMyAssignmentsQuery request, CancellationToken cancellationToken)
    {
        var callerUserId = _userContext.RequireUserId();
        var callerEmployee = await _uow.Employees
            .GetByUserIdAsync(callerUserId, cancellationToken);

        // Authenticated but no Employee link -> empty list (not 404, not
        // 403). The UI shows "no assignments" with a hint to contact an
        // Admin to link their Identity account to an Employee row.
        if (callerEmployee is null)
            return Array.Empty<AssetAssignmentDto>();

        var assignments = await _uow.AssetAssignments
            .GetActiveByEmployeeIdAsync(callerEmployee.Id, cancellationToken);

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
