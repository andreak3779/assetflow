// Tests/Builders/EmployeeBuilder.cs
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.ValueObjects;

namespace AssetFlow.Tests.Builders;

public class EmployeeBuilder
{
    private string _employeeNumber = "EMP-00001";
    private string _firstName = "Jane";
    private string _lastName = "Doe";
    private string _email = "jane.doe@example.com";
    private Guid? _departmentId = null;
    private Guid? _managerId = null;

    public EmployeeBuilder WithEmployeeNumber(string employeeNumber) { _employeeNumber = employeeNumber; return this; }
    public EmployeeBuilder WithFirstName(string firstName) { _firstName = firstName; return this; }
    public EmployeeBuilder WithLastName(string lastName) { _lastName = lastName; return this; }
    public EmployeeBuilder WithEmail(string email) { _email = email; return this; }
    public EmployeeBuilder WithDepartment(Guid departmentId) { _departmentId = departmentId; return this; }
    public EmployeeBuilder WithManager(Guid managerId) { _managerId = managerId; return this; }

    public Employee Build() =>
        Employee.Create(_firstName, _lastName, _email, EmployeeNumber.Create(_employeeNumber),
                        _departmentId, _managerId);

    public Employee BuildDeactivated()
    {
        var employee = Build();
        employee.Deactivate();
        return employee;
    }
}
