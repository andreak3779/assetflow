using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Creates a new <see cref="Employee"/>. Domain factory validates
/// first name, last name, and email are non-empty.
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
        var employee = Employee.Create(request.FirstName, request.LastName, request.Email);

        await _uow.Employees.AddAsync(employee, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return employee.EmployeeID;
    }
}