using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>
/// P3.1: read-only reporting endpoints. All endpoints require the
/// <see cref="AuthorizationPolicies.AdminOrAuditor"/> policy — Admins
/// for day-to-day ops, Auditors for compliance/audit-trail reads.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize(Policy = AuthorizationPolicies.AdminOrAuditor)]
public class ReportsController : ControllerBase
{
    private readonly ISender _sender;

    public ReportsController(ISender sender) => _sender = sender;

    /// <summary>
    /// One row per <c>AssetStatus</c> — Available / Assigned /
    /// UnderMaintenance / Retired / Disposed. Zero-count statuses
    /// are included so the UI always has a complete legend.
    /// </summary>
    [HttpGet("assets-by-status")]
    [ProducesResponseType(typeof(AssetsByStatusReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AssetsByStatusReportDto>> GetAssetsByStatus(CancellationToken ct)
        => Ok(await _sender.Send(new GetAssetsByStatusReportQuery(), ct));

    /// <summary>
    /// Available assets whose <c>WarrantyExpiry</c> falls in the next
    /// <paramref name="withinDays"/> days (default 30). Ordered by
    /// expiry ascending. <c>DaysUntilExpiry</c> is derived server-side.
    /// </summary>
    [HttpGet("warranty-expiring")]
    [ProducesResponseType(typeof(WarrantyExpiringReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<WarrantyExpiringReportDto>> GetWarrantyExpiring(
        [FromQuery] int withinDays = 30,
        CancellationToken ct = default)
        => Ok(await _sender.Send(new GetWarrantyExpiringReportQuery(withinDays), ct));

    /// <summary>
    /// One row per department — active-assignment count and headcount.
    /// Departments with no employees still appear with zeros so the
    /// chart legend is complete.
    /// </summary>
    [HttpGet("assignments-by-department")]
    [ProducesResponseType(typeof(AssignmentsByDepartmentReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AssignmentsByDepartmentReportDto>> GetAssignmentsByDepartment(CancellationToken ct)
        => Ok(await _sender.Send(new GetAssignmentsByDepartmentReportQuery(), ct));
}
