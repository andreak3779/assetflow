namespace AssetFlow.Domain.Entities;
public class Employee
{
    public Guid EmployeeID { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Email { get; private set; }
    public bool IsActive { get; private set; }

    private Employee()
    {
        FirstName = null!;
        LastName = null!;
        Email = null!;
    }

    public static Employee Create(string firstName, string lastName, string email)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name cannot be null or empty.", nameof(firstName));
        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name cannot be null or empty.", nameof(lastName));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be null or empty.", nameof(email));

        return new Employee
        {
            EmployeeID = Guid.NewGuid(),
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            IsActive = true
        };
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}