using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>Read-only employee lookup. P0 ships GET-only; write endpoints land with the Employee management UI (P5).</summary>
[ApiController]
[Route("api/employees")]
public class EmployeesController : ControllerBase
{
    private readonly ISender _sender;
    public EmployeesController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> List(CancellationToken ct)
        => Ok(await _sender.Send(new GetAllEmployeesQuery(), ct));
}
