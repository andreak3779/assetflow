using AssetFlow.Domain.Enums;

namespace AssetFlow.Application.Dtos;

/// <summary>
/// Result of a successful <c>/api/auth/login</c> or
/// <c>/api/auth/refresh</c> call. Carries the access token, the opaque
/// refresh token (caller persists client-side; server stores on the user
/// row), the access-token expiry, and the granted roles.
///
/// Pass D: <c>Roles</c> is <c>IReadOnlyCollection&lt;string&gt;</c>
/// (the role names) on the wire, not the <see cref="UserRole"/> enum.
/// Rationale: the wire format is the contract; ASP.NET Core Identity
/// already stores role names as strings, and the JWT-bearer middleware
/// reads them as strings from claims. Serialising as the enum would
/// be lossy (custom role names, future <c>Auditor</c> + <c>AuditorReadOnly</c>
/// variations) and would couple the wire to the enum's declaration
/// order. The server-side enum (<c>UserRole</c>) is still the source
/// of truth inside the process; the boundary just maps
/// <c>enum -> ToString()</c>.
/// </summary>
public sealed record LoginResultDto(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    string UserId,
    string Email,
    IReadOnlyCollection<string> Roles);

/// <summary>Login request body. Email + password.</summary>
public sealed record LoginRequestDto(string Email, string Password);

/// <summary>Refresh request body. Opaque refresh token from the prior login.</summary>
public sealed record RefreshTokenRequestDto(string RefreshToken);