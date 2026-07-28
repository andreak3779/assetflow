using System.Text.RegularExpressions;

namespace AssetFlow.Domain.Entities;

public class Vendor
{
    private static readonly Regex EmailRegex =
        new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string ContactEmail { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;

    private Vendor() { }

    public static Vendor Create(string name, string contactEmail, string phone)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Vendor name cannot be null or empty.", nameof(name));

        if (string.IsNullOrWhiteSpace(contactEmail) || !EmailRegex.IsMatch(contactEmail))
            throw new ArgumentException("Invalid contact email format.", nameof(contactEmail));

        return new Vendor
        {
            Id = Guid.NewGuid(),
            Name = name,
            ContactEmail = contactEmail,
            Phone = phone ?? string.Empty
        };
    }
}
