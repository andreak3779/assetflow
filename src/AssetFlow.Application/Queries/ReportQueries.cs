using AssetFlow.Application.Dtos;
using MediatR;

namespace AssetFlow.Application.Queries;

/// <summary>
/// P3.1.a: returns a row-per-<c>AssetStatus</c> count of the entire asset
/// fleet. Backed by <c>IAssetRepository.GetCountByStatusAsync</c> which
/// seeds every enum value (so the UI always sees all five rows).
/// </summary>
public record GetAssetsByStatusReportQuery()
    : IRequest<AssetsByStatusReportDto>;

/// <summary>
/// P3.1.b: returns Available assets whose <c>WarrantyExpiry</c> falls
/// within the next <c>WithinDays</c> calendar days. Default 30 — matches
/// the convention used by Linear / Jira / most IT asset SaaS tools.
/// Validator enforces 1..365.
/// </summary>
public record GetWarrantyExpiringReportQuery(
    int WithinDays = 30) : IRequest<WarrantyExpiringReportDto>;

/// <summary>
/// P3.1.c: returns one row per active department with the count of
/// currently-active assignments held by employees of that department
/// and the department's headcount. Read-only.
/// </summary>
public record GetAssignmentsByDepartmentReportQuery()
    : IRequest<AssignmentsByDepartmentReportDto>;
