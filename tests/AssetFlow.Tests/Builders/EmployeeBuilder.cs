// Tests/Builders/EmployeeBuilder.cs
using AssetFlow.Domain.Entities;

namespace AssetFlow.Tests.Builders;

public class EmployeeBuilder
{
    private string _firstName = "Jane";
    private string _lastName = "Doe";
    private string _email = "jane.doe@example.com";

    public EmployeeBuilder WithFirstName(string firstName) { _firstName = firstName; return this; }
    public EmployeeBuilder WithLastName(string lastName) { _lastName = lastName; return this; }
    public EmployeeBuilder WithEmail(string email) { _email = email; return this; }

    public Employee Build() =>
        Employee.Create(_firstName, _lastName, _email);

    public Employee BuildDeactivated()
    {
        var employee = Build();
        employee.Deactivate();
        return employee;
    }
}
