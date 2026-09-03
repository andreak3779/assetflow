using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>
/// P2.5 / P3.4: assignment read endpoints. Default policy is
/// <see cref="AuthorizationPolicies.Authenticated"/> — every signed-in
/// user can call the controller — but per-action policies restrict
/// individual reads (the handler also enforces manager-of-own-team
/// semantics for the team endpoint, so a tampered token cannot bypass
/// the policy by skipping the controller-level check).
///
/// Scope:
///   - <c>GET /api/assignments/my</c> — caller's own active assignments.
///     Any authenticated user.
///   - <c>GET /api/assignments/team/{managerId}</c> — Manager (own team
///     only), Admin, Auditor. P2.5 wiring (Pass C5).
///   - <c>GET /api/assignments</c> — every active assignment across the
///     org. Admin / Auditor only.
/// </summary>
[ApiController]
[Route("api/assignments")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public class AssignmentsController : ControllerBase
{
    private readonly ISender _sender;

    public AssignmentsController(ISender sender) => _sender = sender;

    /// <summary>
    /// Active assignments held by the caller. Resolves the caller's
    /// <c>Employee.Id</c> via the Identity user id. Returns an empty
    /// list (not 404) if the caller isn't linked to an Employee row —
    /// the UI shows a friendly "no assignments" state.
    /// </summary>
    [HttpGet("my")]
    [ProducesResponseType(typeof(IReadOnlyList<AssetAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<AssetAssignmentDto>>> GetMyAssignments(
        CancellationToken ct)
        => Ok(await _sender.Send(new GetMyAssignmentsQuery(), ct));

    /// <summary>
    /// Active assignments held by the direct reports of <paramref name="managerId"/>.
    ///
    /// Authorization:
    ///   - Admin / Auditor: any <paramref name="managerId"/>.
    ///   - Manager: only their own team (handler enforces
    ///     <c>callerEmployee.Id == managerId</c>).
    ///   - Employee / anonymous: 403 (anonymous is 401 via [Authorize]).
    /// </summary>
    [HttpGet("team/{managerId:guid}")]
    [ProducesResponseType(typeof(IReadOnlyList<AssetAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<AssetAssignmentDto>>> GetTeamAssignments(
        Guid managerId, CancellationToken ct)
        => Ok(await _sender.Send(new GetTeamAssignmentsQuery(managerId), ct));

    /// <summary>
    /// Every active assignment across the org. Admin / Auditor only
    /// — the per-action policy enforces the gate so a tampered token
    /// can't skip past it.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.AdminOrAuditor)]
    [ProducesResponseType(typeof(IReadOnlyList<AssetAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<AssetAssignmentDto>>> GetAllActiveAssignments(
        CancellationToken ct)
        => Ok(await _sender.Send(new GetAllActiveAssignmentsQuery(), ct));
}
