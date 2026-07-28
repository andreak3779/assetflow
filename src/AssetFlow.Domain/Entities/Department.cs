namespace AssetFlow.Domain.Entities;

public class Department
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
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

    public void Deactivate()
    {
        IsActive = false;
    }
}