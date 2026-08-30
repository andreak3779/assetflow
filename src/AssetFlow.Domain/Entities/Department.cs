namespace AssetFlow.Domain.Entities;

public class Department
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    /// <summary>
    /// Optional FK to the <see cref="Employee"/> who manages this
    /// department. A department can exist without a manager (e.g. a new
    /// department created before anyone is assigned to lead it), so the
    /// FK is nullable. The reverse navigation (Employee.DepartmentId)
    /// points back here — Department is the parent of the org structure.
    /// </summary>
    public Guid? ManagerId { get; private set; }
    public bool IsActive { get; private set; }

    private Department() { }

    public static Department Create(string name, string code)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new System.ArgumentException("Department name cannot be null or empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(code))
            throw new System.ArgumentException("Department code cannot be null or empty.", nameof(code));

        return new Department
        {
            Id = Guid.NewGuid(),
            Name = name,
            Code = code,
            IsActive = true
        };
    }

    /// <summary>
    /// Creates a new department with an optional manager. Prefer this
    /// overload in <c>SeedDataHostedService</c> when wiring the org
    /// structure (one manager per department).
    /// </summary>
    public static Department Create(string name, string code, Guid? managerId)
    {
        var department = Create(name, code);
        department.ManagerId = managerId;
        return department;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Assigns or clears the department's manager. Reassignable; the
    /// underlying column tracks who manages the department today, not a
    /// history of past managers.
    /// </summary>
    public void SetManager(Guid? managerId)
    {
        ManagerId = managerId;
    }
}