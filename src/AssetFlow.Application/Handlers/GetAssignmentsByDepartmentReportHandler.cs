using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// P3.1.c: assignments-by-department report. Joins
/// <c>Employees × Departments × ActiveAssignments</c> using the
/// per-key Count + <c>Task.WhenAll</c> pattern (P0.0.7) so the Cosmos
/// EF provider doesn't have to translate a GROUP BY across partitions.
///
/// The fan-out is two passes:
///   1. <c>IEmployeeRepository.GetCountByDepartmentAsync</c> — deptId → headcount
///   2. <c>IAssetAssignmentRepository.GetActiveCountsByEmployeeIdsAsync</c>
///      — employeeId → active assignment count
/// The handler then joins the two in memory and emits one row per
/// active department. Read-only — never calls SaveChanges.
/// </summary>
public class GetAssignmentsByDepartmentReportHandler
    : IRequestHandler<GetAssignmentsByDepartmentReportQuery, AssignmentsByDepartmentReportDto>
{
    private readonly IUnitOfWork _uow;

    public GetAssignmentsByDepartmentReportHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<AssignmentsByDepartmentReportDto> Handle(
        GetAssignmentsByDepartmentReportQuery request, CancellationToken cancellationToken)
    {
        var departments = await _uow.Departments.GetAllAsync(cancellationToken);

        // No departments → empty report (not an error). The chart renders
        // an empty state ("No departments configured").
        if (departments.Count == 0)
            return new AssignmentsByDepartmentReportDto(Array.Empty<AssignmentsByDepartmentRowDto>());

        var headcountByDept = await _uow.Employees.GetCountByDepartmentAsync(cancellationToken);

        // Build a deptId → employees lookup once so we can sum per-employee
        // active assignment counts. Avoids re-fetching employees via repo
        // (the per-dept join is cheap in memory).
        var employeesByDept = (await _uow.Employees.GetAllAsync(cancellationToken))
            .Where(e => e.DepartmentId.HasValue)
            .GroupBy(e => e.DepartmentId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Fan out one Count per employee (per-key, Cosmos-safe). This
        // produces employeeId → activeAssignmentCount.
        var allEmployeeIds = employeesByDept.Values.SelectMany(list => list.Select(e => e.Id));
        var activeCountByEmployee = await _uow.AssetAssignments
            .GetActiveCountsByEmployeeIdsAsync(allEmployeeIds, cancellationToken);

        // Compose one row per department. Departments with no employees
        // still appear (Headcount = 0, ActiveAssignments = 0) so the bar
        // chart legend stays complete.
        var rows = departments
            .OrderBy(d => d.Name)
            .Select(d =>
            {
                var headcount = headcountByDept.GetValueOrDefault(d.Id);
                var activeAssignments = employeesByDept.TryGetValue(d.Id, out var emps)
                    ? emps.Sum(e => activeCountByEmployee.GetValueOrDefault(e.Id))
                    : 0;
                return new AssignmentsByDepartmentRowDto(
                    d.Id, d.Name, activeAssignments, headcount);
            })
            .ToList();

        return new AssignmentsByDepartmentReportDto(rows);
    }
}
