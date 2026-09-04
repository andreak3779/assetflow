using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>
/// Vendor CRUD. Reads are open to any authenticated user; writes are
/// Admin-only (per the plan's authorization table — `POST /api/vendors`
/// and `PUT /api/vendors/{id}` are Admin).
/// </summary>
[ApiController]
[Route("api/vendors")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public class VendorsController : ControllerBase
{
    private readonly ISender _sender;
    public VendorsController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<VendorDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<VendorDto>>> List(CancellationToken ct)
        => Ok(await _sender.Send(new GetAllVendorsQuery(), ct));

    /// <summary>
    /// P2 close-out: creates a new vendor. Body is <see cref="CreateVendorDto"/>;
    /// route returns 201 with the new vendor id.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateVendorDto body, CancellationToken ct)
    {
        var id = await _sender.Send(new CreateVendorCommand(
            body.Name, body.ContactEmail, body.Phone), ct);
        return CreatedAtAction(nameof(List), new { id }, id);
    }

    /// <summary>
    /// P2 close-out: updates an existing vendor's freely-editable
    /// fields. Body is <see cref="UpdateVendorDto"/>; <c>vendorId</c> in
    /// the body must match the route's <c>{id}</c> or the handler
    /// returns 400 (consistent with <c>PUT /api/assets/{id}</c>).
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id, [FromBody] UpdateVendorDto body, CancellationToken ct)
    {
        if (body.VendorId != id)
            return BadRequest(new { detail = "VendorId in body does not match route id." });

        var updated = await _sender.Send(new UpdateVendorCommand(
            id, body.Name, body.ContactEmail, body.Phone), ct);
        return updated ? NoContent() : NotFound();
    }
}
