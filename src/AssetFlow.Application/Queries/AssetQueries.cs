using AssetFlow.Application.Dtos;
using AssetFlow.Domain.Enums;
using MediatR;

namespace AssetFlow.Application.Queries;

/// <summary>
/// Query to fetch a single asset by id. (Handler implementation: Week 3.)
/// </summary>
public record GetAssetByIdQuery(Guid AssetId) : IRequest<AssetDetailDto?>;

/// <summary>
/// Query to fetch a paged list of assets, optionally filtered by status and category.
/// (Handler implementation: Week 3.)
/// </summary>
public record GetAssetsQuery(
    AssetStatus? Status,
    Guid? CategoryId,
    int PageNumber,
    int PageSize) : IRequest<PagedResultDto<AssetDto>>;

/// <summary>
/// Query to fetch a paged list of asset issues. (Handler: Week 3.)
/// </summary>
public record GetIssuesQuery(
    AssetIssueStatus? Status,
    Guid? AssetId,
    int PageNumber,
    int PageSize) : IRequest<PagedResultDto<AssetIssueDto>>;

/// <summary>
/// Query to fetch the dashboard summary. (Handler: Week 3.)
/// </summary>
public record GetDashboardSummaryQuery : IRequest<DashboardSummaryDto>;
/// <summary>
/// Query to fetch all active asset assignments held by the direct
/// reports of a given manager. P2.5: powers the "team assignments"
/// view that lets a Manager see what their reports have checked out.
///
/// Authorization (P2.5): the handler requires the caller to be an
/// Admin. Manager-as-team-owner authorization (caller's
/// ApplicationUser.EmployeeId == ManagerId) lands in P1.1 once the
/// user-employee link is wired. Until then, an Admin is the only
/// role that can run this query — Managers who want their own team
/// need to ask an Admin to run it for them.
/// </summary>
public record GetTeamAssignmentsQuery(Guid ManagerId) : IRequest<IReadOnlyList<AssetAssignmentDto>>;

/// <summary>
/// P3.4 / C7: active assignments held by the caller. The handler
/// resolves the caller's <c>Employee.Id</c> via
/// <see cref="IUserContext.UserId"/> -> <c>ApplicationUser.EmployeeId</c>
/// -> <c>Employee.Id</c>, then queries for that employee's active
/// assignments. Anonymous callers should never reach the handler —
/// the controller-level <c>[Authorize]</c> returns 401 first.
/// </summary>
public record GetMyAssignmentsQuery : IRequest<IReadOnlyList<AssetAssignmentDto>>;

/// <summary>
/// P3.4 / C7: every active assignment across the whole org. Admin /
/// Auditor only — enforced at the controller via
/// <c>[Authorize(Policy = AuthorizationPolicies.AdminOrAuditor)]</c>.
/// </summary>
public record GetAllActiveAssignmentsQuery : IRequest<IReadOnlyList<AssetAssignmentDto>>;
