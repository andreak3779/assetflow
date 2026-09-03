using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// P3.4 / C7: every active assignment across the whole org. The
/// Admin / Auditor gate lives at the controller via
/// <c>[Authorize(Policy = AuthorizationPolicies.AdminOrAuditor)]</c>;
/// the handler itself is a thin pass-through so it stays trivially
/// testable without per-test authorization plumbing.
/// </summary>
public class GetAllActiveAssignmentsHandler : IRequestHandler<GetAllActiveAssignmentsQuery, IReadOnlyList<AssetAssignmentDto>>
{
    private readonly IUnitOfWork _uow;

    public GetAllActiveAssignmentsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<AssetAssignmentDto>> Handle(
        GetAllActiveAssignmentsQuery request, CancellationToken cancellationToken)
    {
        var assignments = await _uow.AssetAssignments
            .GetAllActiveAsync(cancellationToken);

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
