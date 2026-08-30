using Microsoft.AspNetCore.Identity;

namespace AssetFlow.Infrastructure.Identity;

/// <summary>
/// Identity role for the AssetFlow API. The role name carries the
/// <see cref="AssetFlow.Domain.Enums.UserRole"/> string value (e.g.
/// <c>"Admin"</c>); the int PK is <c>IdentityRole</c>'s default.
/// </summary>
public class ApplicationRole : IdentityRole
{
}