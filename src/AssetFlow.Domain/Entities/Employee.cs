using AssetFlow.Domain.ValueObjects;

namespace AssetFlow.Domain.Entities;
public class Employee
{
    public Guid Id { get; private set; }
    public EmployeeNumber EmployeeNumber { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Email { get; private set; }
    /// <summary>
    /// Optional FK to the <see cref="Department"/> the employee belongs to.
    /// Nullable because an employee can exist before being assigned to a
    /// department (e.g. just-onboarded). Departments are the parent of the
    /// org structure; <see cref="Department.ManagerId"/> is the reverse.
    /// </summary>
    public Guid? DepartmentId { get; private set; }
    /// <summary>
    /// Optional self-referencing FK to the employee's direct manager.
    /// Nullable because the top of the org chart (CEO / dept head) has
    /// no manager. Guarded against self-management in <see cref="Create"/>
    /// — an employee cannot manage themselves, which would create a cycle
    /// in the direct-reports query.
    /// </summary>
    public Guid? ManagerId { get; private set; }
    public bool IsActive { get; private set; }

    private Employee()
    {
        EmployeeNumber = null!;
        FirstName = null!;
        LastName = null!;
        Email = null!;
    }

    public static Employee Create(string firstName, string lastName, string email, EmployeeNumber employeeNumber)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name cannot be null or empty.", nameof(firstName));
        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name cannot be null or empty.", nameof(lastName));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be null or empty.", nameof(email));
        ArgumentNullException.ThrowIfNull(employeeNumber);

        return new Employee
        {
            Id = Guid.NewGuid(),
            EmployeeNumber = employeeNumber,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            IsActive = true
        };
    }

    /// <summary>
    /// Creates a new employee with optional department and manager links.
    /// Pass <paramref name="managerId"/> only after the manager's row
    /// has been persisted — the FK is enforced at the relational layer
    /// (SQLite fallback) but not at the Cosmos storage layer.
    /// </summary>
    public static Employee Create(
        string firstName,
        string lastName,
        string email,
        EmployeeNumber employeeNumber,
        Guid? departmentId,
        Guid? managerId)
    {
        var employee = Create(firstName, lastName, email, employeeNumber);
        // Self-management is rejected at creation time — the Id is
        // assigned in the base Create(...) factory, so we can compare
        // against it here.
        if (managerId.HasValue && managerId.Value == employee.Id)
            throw new ArgumentException(
                "An employee cannot manage themselves (ManagerId equals Id).",
                nameof(managerId));

        employee.DepartmentId = departmentId;
        employee.ManagerId = managerId;
        return employee;
    }

    /// <summary>
    /// Assigns or clears the employee's direct manager. Rejects
    /// self-management (ManagerId == Id) so the direct-reports query
    /// can never produce a cycle. The Create(...) factory enforces the
    /// same rule on initial assignment.
    /// </summary>
    public void SetManager(Guid? managerId)
    {
        if (managerId.HasValue && managerId.Value == Id)
            throw new ArgumentException(
                "An employee cannot manage themselves (ManagerId equals Id).",
                nameof(managerId));

        ManagerId = managerId;
    }

    /// <summary>
    /// Assigns or clears the employee's home department. Rejects
    /// <see cref="Guid.Empty"/> (a malformed FK) so the column never
    /// holds a sentinel that would fail the relational FK constraint on
    /// the SQLite fallback.
    ///
    /// P3.7: added so the seed can wire the org structure in a second
    /// pass — the department's manager isn't known when the employee rows
    /// are first created, so the link has to be set afterwards.
    /// </summary>
    public void SetDepartment(Guid? departmentId)
    {
        if (departmentId.HasValue && departmentId.Value == Guid.Empty)
            throw new ArgumentException(
                "DepartmentId must be a non-empty Guid when provided.",
                nameof(departmentId));

        DepartmentId = departmentId;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}