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
/// Asset CRUD + assign/return. Thin HTTP layer — every method dispatches
/// to a MediatR handler; the global exception middleware maps domain
/// exceptions to the right HTTP status (see <c>ExceptionMiddleware</c>).
///
/// P1.6: writes require <c>ManagerOrAbove</c> (or <c>AdminOnly</c> for
/// create/update); reads require any authenticated user. The operator's
/// user id is resolved by handlers from <c>IUserContext</c> — it's no
/// longer on the public request shape.
/// </summary>
[ApiController]
[Route("api/assets")]
[Authorize] // default: any signed-in user (overridden per-action where needed)
public class AssetsController : ControllerBase
{
    private readonly ISender _sender;

    public AssetsController(ISender sender) => _sender = sender;

    /// <summary>List assets, paged, optionally filtered by status and category.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<AssetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResultDto<AssetDto>>> List(
        [FromQuery] AssetStatus? status,
        [FromQuery] Guid? categoryId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
        => Ok(await _sender.Send(new GetAssetsQuery(status, categoryId, pageNumber, pageSize), ct));

    /// <summary>Get a single asset by id. 404 if missing.</summary>
    [HttpGet("{id:guid}", Name = "GetAssetById")]
    [ProducesResponseType(typeof(AssetDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var dto = await _sender.Send(new GetAssetByIdQuery(id), ct);
        if (dto is null) return NotFound();
        return Ok(dto);
    }

    /// <summary>Create a new asset. 201 with Location header. Admin only.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(typeof(AssetDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssetDetailDto>> Create(
        [FromBody] CreateAssetCommand command,
        CancellationToken ct)
    {
        var id = await _sender.Send(command, ct);

        // Re-fetch to return the full DTO (with server-set fields like Id).
        var dto = await _sender.Send(new GetAssetByIdQuery(id), ct);
        return CreatedAtRoute("GetAssetById", new { id }, dto);
    }

    /// <summary>Update descriptive fields on an existing asset. Status transitions go through the dedicated endpoints. Admin only.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateAssetCommand command,
        CancellationToken ct)
    {
        // The handler expects AssetId on the command. If the caller supplied
        // a different id in the body, prefer the route id (REST convention).
        if (command.AssetId != id)
        {
            return BadRequest(new { error = "AssetId in the body must match the route." });
        }

        await _sender.Send(command, ct);
        return NoContent();
    }

    /// <summary>Assign an asset to an employee. Returns the new assignment id. Manager or above.</summary>
    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOrAbove)]
    [ProducesResponseType(typeof(AssignAssetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssignAssetResponse>> Assign(
        Guid id,
        [FromBody] AssignAssetRequest body,
        CancellationToken ct)
    {
        var command = new AssignAssetCommand(id, body.EmployeeId, body.Notes);
        var assignmentId = await _sender.Send(command, ct);
        return Ok(new AssignAssetResponse(assignmentId));
    }

    /// <summary>Return a previously-assigned asset. Closes the active assignment. Manager or above.</summary>
    [HttpPost("{id:guid}/return")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOrAbove)]
    [ProducesResponseType(typeof(ReturnAssetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnAssetResponse>> Return(
        Guid id,
        CancellationToken ct)
    {
        var command = new ReturnAssetCommand(id);
        var assignmentId = await _sender.Send(command, ct);
        return Ok(new ReturnAssetResponse(assignmentId));
    }
}

/// <summary>Assign-asset request body — just the employee id; operator comes from the JWT.</summary>
public record AssignAssetRequest(Guid EmployeeId, string? Notes = null);

/// <summary>Response envelope for an assignment action.</summary>
public record AssignAssetResponse(Guid AssignmentId);

/// <summary>Response envelope for a return action.</summary>
public record ReturnAssetResponse(Guid AssignmentId);