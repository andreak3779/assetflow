namespace AssetFlow.Domain.ValueObjects;

public record EmployeeNumber
{
    public string Value { get; private set; }

    private EmployeeNumber(string value)
    {
        Value = value;
    }

    public static EmployeeNumber Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Employee number cannot be null or empty.");
        }
        if (!System.Text.RegularExpressions.Regex.IsMatch(value, @"^EMP-\d{5}$"))
        {
            throw new ArgumentException("Invalid employee number format. Expected format: EMP-XXXXX where X is a digit.");
        }
        // Validation logic can be added here if needed
        return new EmployeeNumber(value);
    }
}