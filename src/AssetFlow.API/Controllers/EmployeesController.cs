using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>
/// Employee lookup and onboarding. Reads are open to any authenticated
/// user; creating an employee is Admin-only per the plan's authorization
/// table. P0 shipped GET-only; the write endpoint lands now that the
/// Employee management UI (P5) consumes it.
/// </summary>
[ApiController]
[Route("api/employees")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public class EmployeesController : ControllerBase
{
    private readonly ISender _sender;
    public EmployeesController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> List(CancellationToken ct)
        => Ok(await _sender.Send(new GetAllEmployeesQuery(), ct));

    /// <summary>
    /// Registers a new employee. Body is <see cref="CreateEmployeeDto"/>;
    /// <c>employeeNumber</c> must match the <c>EMP-NNNNN</c> format and
    /// <c>departmentId</c> / <c>managerId</c> are optional org-structure
    /// links. Returns 201 with the new employee's id.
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
        [FromBody] CreateEmployeeDto body, CancellationToken ct)
    {
        var id = await _sender.Send(new CreateEmployeeCommand(
            body.EmployeeNumber,
            body.FirstName,
            body.LastName,
            body.Email,
            body.DepartmentId,
            body.ManagerId), ct);
        return CreatedAtAction(nameof(List), new { id }, id);
    }
}
