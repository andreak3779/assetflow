using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to register a new employee.
/// </summary>
public record CreateEmployeeCommand(
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string Email,
    Guid? DepartmentId = null,
    Guid? ManagerId = null) : IRequest<Guid>;