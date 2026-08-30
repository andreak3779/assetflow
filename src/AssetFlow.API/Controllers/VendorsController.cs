using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>Read-only vendor lookup. P0 ships GET-only; write endpoints land with the Vendor management UI (P5).</summary>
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
}
