using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>
/// P3.2: dashboard summary endpoint. Any signed-in user can call this
/// — the handler applies role-scoped filtering (Admin/Auditor see
/// everything, Manager sees their team, Employee sees themselves).
/// The controller only enforces "must be authenticated"; the
/// scoping happens inside the handler so the same endpoint URL works
/// for all roles.
/// </summary>
[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public class DashboardController : ControllerBase
{
    private readonly ISender _sender;

    public DashboardController(ISender sender) => _sender = sender;

    /// <summary>
    /// Role-scoped summary stats. The <c>Scope</c> field in the
    /// response tells the UI which slice of the data it represents
    /// (<c>"all"</c> / <c>"team"</c> / <c>"self"</c> / <c>"unknown"</c>).
    /// </summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken ct)
        => Ok(await _sender.Send(new GetDashboardSummaryQuery(), ct));
}
