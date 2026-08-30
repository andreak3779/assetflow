using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>Read-only department lookup. P0 ships GET-only; write endpoints land with the Department management UI (P5).</summary>
[ApiController]
[Route("api/departments")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public class DepartmentsController : ControllerBase
{
    private readonly ISender _sender;
    public DepartmentsController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DepartmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> List(CancellationToken ct)
        => Ok(await _sender.Send(new GetAllDepartmentsQuery(), ct));
}
