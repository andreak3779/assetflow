using System.Security.Claims;
using AssetFlow.Domain.Enums;

namespace AssetFlow.Application.Abstractions;

/// <summary>
/// JWT issuance + validation contract. Owns the symmetric signing key
/// and the access-token lifetime. Refresh tokens are opaque random
/// strings (256-bit) stored as <c>ApplicationUser.RefreshToken</c> with
/// their own expiry — not JWTs themselves.
///
/// <see cref="IJwtService"/> deliberately exposes the issuance +
/// refresh-input shapes only; the JWT bearer middleware is wired in
/// P1.3 against the same <see cref="JwtSettings"/> instance.
/// </summary>
public interface IJwtService
{
    /// <summary>Issue a short-lived access token (default 15 min) for a user + role set.</summary>
    JwtAccessToken IssueAccessToken(string userId, IReadOnlyCollection<UserRole> roles);

    /// <summary>
    /// Validate an incoming access token and return the principal. Throws
    /// <see cref="InvalidJwtException"/> on bad signature, expired,
    /// wrong issuer, or wrong audience.
    /// </summary>
    ClaimsPrincipal ValidateAccessToken(string token);

    /// <summary>Generate a cryptographically random opaque refresh-token string (base64url-encoded 32 bytes).</summary>
    string GenerateRefreshToken();
}

/// <summary>Issued access token + its expiry timestamp (UTC).</summary>
public sealed record JwtAccessToken(string Token, DateTimeOffset ExpiresAt);