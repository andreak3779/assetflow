using AssetFlow.Application.Dtos;

namespace AssetFlow.Application.Abstractions;

/// <summary>
/// Auth-side service used by the login + refresh handlers. Hides all
/// Identity types behind a small, primitive-only contract so the
/// Application layer doesn't need a reference to Infrastructure.
/// </summary>
public interface IAuthTokenIssuer
{
    /// <summary>
    /// Verify email + password against the user store. On success,
    /// issue a new access + refresh token pair and persist the rotated
    /// refresh token. Throws <see cref="AuthenticationException"/> on
    /// bad credentials.
    /// </summary>
    Task<LoginResultDto> AuthenticateAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>
    /// Exchange a refresh token for a new pair. Throws
    /// <see cref="AuthenticationException"/> on unknown / expired tokens.
    /// </summary>
    Task<LoginResultDto> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
}