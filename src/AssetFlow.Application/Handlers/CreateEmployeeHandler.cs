using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.ValueObjects;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Creates a new <see cref="Employee"/>. Domain factory validates
/// first name, last name, and email are non-empty and constructs the
/// <see cref="EmployeeNumber"/> value object.
/// </summary>
public class CreateEmployeeHandler : IRequestHandler<CreateEmployeeCommand, Guid>
{
    private readonly IUnitOfWork _uow;

    public CreateEmployeeHandler(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<Guid> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employeeNumber = EmployeeNumber.Create(request.EmployeeNumber);
        var employee = Employee.Create(
            request.FirstName,
            request.LastName,
            request.Email,
            employeeNumber,
            request.DepartmentId,
            request.ManagerId);

        await _uow.Employees.AddAsync(employee, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return employee.Id;
    }
}