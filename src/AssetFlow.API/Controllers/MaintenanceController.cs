using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>
/// Maintenance record CRUD. Reads are open to any authenticated user;
/// writes (create / update / complete) are Admin-only per the plan's
/// authorization table.
/// P2 close-out: this controller is new — the Application-layer
/// commands/handlers existed but were never wired to HTTP. The
/// `GET /api/maintenance` listing endpoint is intentionally absent
/// because <c>GetMaintenanceRecordsQuery</c> was deferred to P5 (no
/// consumers yet); it will be added when the maintenance history UI
/// lands.
/// </summary>
[ApiController]
[Route("api/maintenance")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public class MaintenanceController : ControllerBase
{
    private readonly ISender _sender;
    public MaintenanceController(ISender sender) => _sender = sender;

    /// <summary>
    /// P2 close-out: creates a new scheduled maintenance record and
    /// flips the referenced asset into <c>UnderMaintenance</c>. The
    /// operator identity is resolved by the handler from
    /// <c>IUserContext</c> — the body never carries it.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateMaintenanceRecordDto body, CancellationToken ct)
    {
        var id = await _sender.Send(new CreateMaintenanceRecordCommand(
            body.AssetId,
            body.Title,
            body.Description,
            body.Type,
            body.ScheduledDate,
            body.Cost,
            body.VendorId,
            body.Notes), ct);
        return CreatedAtAction(nameof(Create), new { id }, id);
    }

    /// <summary>
    /// P2 close-out: updates a maintenance record's scheduling fields.
    /// Body is <see cref="UpdateMaintenanceDto"/>; only valid while the
    /// record is still in <c>Scheduled</c> status. Returns 409 if the
    /// record has been started / completed / cancelled (the entity's
    /// <c>UpdateDetails</c> throws <c>InvalidStatusTransitionException</c>).
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id, [FromBody] UpdateMaintenanceDto body, CancellationToken ct)
    {
        if (body.MaintenanceRecordId != id)
            return BadRequest(new { detail = "MaintenanceRecordId in body does not match route id." });

        var updated = await _sender.Send(new UpdateMaintenanceCommand(
            id,
            body.Title,
            body.Description,
            body.Type,
            body.ScheduledDate,
            body.Cost,
            body.VendorId,
            body.Notes), ct);
        return updated ? NoContent() : NotFound();
    }

    /// <summary>
    /// Completes a scheduled (or in-progress) maintenance record and
    /// returns the associated asset to <c>Available</c> so it can be
    /// assigned again. Body is <see cref="CompleteMaintenanceDto"/>;
    /// <c>maintenanceRecordId</c> in the body must match the route's
    /// <c>{id}</c> or the controller returns 400 (consistent with
    /// <c>PUT /api/maintenance/{id}</c>).
    ///
    /// <c>completedDate</c> and <c>cost</c> are optional — when
    /// <c>completedDate</c> is omitted the domain entity defaults it to
    /// "today" via the injected clock.
    ///
    /// Response: 200 with the completed record's id (the handler's
    /// result), mirroring the other lifecycle action endpoints
    /// (<c>POST /api/assets/{id}/return</c>,
    /// <c>POST /api/issues/{id}/status</c>). Completing an
    /// already-completed record surfaces as 409 Conflict (the entity
    /// throws <c>InvalidStatusTransitionException</c>).
    /// </summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Complete(
        Guid id, [FromBody] CompleteMaintenanceDto body, CancellationToken ct)
    {
        if (body.MaintenanceRecordId != id)
            return BadRequest(new { detail = "MaintenanceRecordId in body does not match route id." });

        var result = await _sender.Send(new CompleteMaintenanceCommand(
            id,
            body.ResolutionNotes,
            body.CompletedDate,
            body.Cost), ct);
        return Ok(result);
    }
}
