using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>
/// Asset CRUD + assign/return. Thin HTTP layer — every method dispatches
/// to a MediatR handler; the global exception middleware maps domain
/// exceptions to the right HTTP status (see <c>ExceptionMiddleware</c>).
///
/// P0 ships without auth. P1 will add <c>[Authorize]</c> attributes and
/// the <c>AssignedByUserId</c> / <c>CreatedByUserId</c> parameters will
/// be derived from the JWT instead of being passed in by the client.
/// </summary>
[ApiController]
[Route("api/assets")]
public class AssetsController : ControllerBase
{
    private readonly ISender _sender;

    public AssetsController(ISender sender) => _sender = sender;

    /// <summary>List assets, paged, optionally filtered by status and category.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<AssetDto>), StatusCodes.Status200OK)]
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
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var dto = await _sender.Send(new GetAssetByIdQuery(id), ct);
        if (dto is null) return NotFound();
        return Ok(dto);
    }

    /// <summary>Create a new asset. 201 with Location header.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(AssetDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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

    /// <summary>Update descriptive fields on an existing asset. Status transitions go through the dedicated endpoints.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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

    /// <summary>Assign an asset to an employee. Returns the new assignment id.</summary>
    [HttpPost("{id:guid}/assign")]
    [ProducesResponseType(typeof(AssignAssetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssignAssetResponse>> Assign(
        Guid id,
        [FromBody] AssignAssetRequest body,
        CancellationToken ct)
    {
        // P0: the operator's user id is passed in the body. P1 will derive
        // it from the JWT and remove this parameter from the public surface.
        var command = new AssignAssetCommand(id, body.EmployeeId, body.AssignedByUserId);
        var assignmentId = await _sender.Send(command, ct);
        return Ok(new AssignAssetResponse(assignmentId));
    }

    /// <summary>Return a previously-assigned asset. Closes the active assignment.</summary>
    [HttpPost("{id:guid}/return")]
    [ProducesResponseType(typeof(ReturnAssetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnAssetResponse>> Return(
        Guid id,
        [FromBody] ReturnAssetRequest body,
        CancellationToken ct)
    {
        var command = new ReturnAssetCommand(id, body.ReturnedByUserId);
        var assignmentId = await _sender.Send(command, ct);
        return Ok(new ReturnAssetResponse(assignmentId));
    }
}

// Request/response envelopes. Kept inside the controller file to avoid
// polluting the Application layer's DTOs with HTTP-only shapes.
public record AssignAssetRequest(Guid EmployeeId, string AssignedByUserId);
public record AssignAssetResponse(Guid AssignmentId);
public record ReturnAssetRequest(string ReturnedByUserId);
public record ReturnAssetResponse(Guid AssignmentId);
