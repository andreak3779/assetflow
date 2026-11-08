using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Enums;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>
/// P3 close-out: HTTP surface for <c>AssetIssue</c> lifecycle.
///
/// Authorization:
///   - Reads (list) and filing (create) require any authenticated user
///     (Employees need to be able to report their own issues).
///   - Status transitions require <see cref="AuthorizationPolicies.ManagerOrAbove"/>
///     — the lifecycle is driven by Managers and Admins. An Employee
///     reporting an issue cannot also self-resolve it; the separation
///     matches the read/write split in the rest of the API.
///
/// Wire-format note: the request body for status transitions is a
/// dedicated <see cref="UpdateIssueStatusDto"/> (not a
/// <c>JsonPatchDocument</c>). The handler validates the state-machine
/// transition and the body; invalid transitions surface as 409
/// Conflict via <c>ExceptionMiddleware</c>.
/// </summary>
[ApiController]
[Route("api/issues")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public class IssuesController : ControllerBase
{
    private readonly ISender _sender;
    public IssuesController(ISender sender) => _sender = sender;

    /// <summary>
    /// Paged list of issues, optionally filtered by <paramref name="status"/>
    /// and <paramref name="assetId"/>. Pushes filters + paging into the
    /// repository (see <see cref="GetIssuesHandler"/>).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<AssetIssueDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResultDto<AssetIssueDto>>> List(
        [FromQuery] AssetIssueStatus? status,
        [FromQuery] Guid? assetId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
        => Ok(await _sender.Send(new GetIssuesQuery(status, assetId, pageNumber, pageSize), ct));

    /// <summary>
    /// File a new issue against an asset. Returns the new issue id.
    /// The asset must exist; the reporter is derived server-side from
    /// the caller's linked Employee row, so the body never carries a
    /// reporter id. A missing asset surfaces as 404 via
    /// <c>KeyNotFoundException</c>; an unlinked caller surfaces as 403
    /// via <c>UnauthorizedAccessException</c>.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateAssetIssueDto body, CancellationToken ct)
    {
        var id = await _sender.Send(new CreateAssetIssueCommand(
            body.AssetId,
            body.Title,
            body.Description,
            body.Priority), ct);
        return CreatedAtAction(nameof(Create), new { id }, id);
    }

    /// <summary>
    /// Transition an issue to a new status. Manager or above. The
    /// handler validates the state-machine transition and the
    /// requirement for resolution notes when transitioning to
    /// <c>Resolved</c>. Invalid transitions surface as 409 Conflict
    /// (the entity throws <c>InvalidStatusTransitionException</c>).
    /// </summary>
    [HttpPost("{id:guid}/status")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOrAbove)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> UpdateStatus(
        Guid id, [FromBody] UpdateIssueStatusDto body, CancellationToken ct)
    {
        if (body.IssueId != id)
            return BadRequest(new { detail = "IssueId in body does not match route id." });

        if (!Enum.TryParse<AssetIssueStatus>(body.NewStatus, ignoreCase: true, out var newStatus))
            return BadRequest(new { detail = $"Unknown status '{body.NewStatus}'." });

        var result = await _sender.Send(new UpdateIssueStatusCommand(
            id, newStatus, body.ResolutionNotes), ct);
        return Ok(result);
    }
}