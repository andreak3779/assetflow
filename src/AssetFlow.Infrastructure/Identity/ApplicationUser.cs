using Microsoft.AspNetCore.Identity;

namespace AssetFlow.Infrastructure.Identity;

/// <summary>
/// Identity user for the AssetFlow API. Links to an optional
/// <c>Employee</c> in the domain, and supports JWT refresh tokens
/// (Week 4 will wire the auth endpoints).
/// </summary>
public class ApplicationUser : IdentityUser
{
    public Guid? EmployeeId { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
}