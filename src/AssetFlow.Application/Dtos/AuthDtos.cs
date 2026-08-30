using AssetFlow.Domain.Enums;

namespace AssetFlow.Application.Dtos;

/// <summary>
/// Result of a successful <c>/api/auth/login</c> or
/// <c>/api/auth/refresh</c> call. Carries the access token, the opaque
/// refresh token (caller persists client-side; server stores on the user
/// row), the access-token expiry, and the granted roles.
/// </summary>
public sealed record LoginResultDto(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    string UserId,
    string Email,
    IReadOnlyCollection<UserRole> Roles);

/// <summary>Login request body. Email + password.</summary>
public sealed record LoginRequestDto(string Email, string Password);

/// <summary>Refresh request body. Opaque refresh token from the prior login.</summary>
public sealed record RefreshTokenRequestDto(string RefreshToken);