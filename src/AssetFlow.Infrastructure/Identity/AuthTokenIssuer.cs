using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace AssetFlow.Infrastructure.Identity;

/// <summary>
/// Production <see cref="IAuthTokenIssuer"/>. Owns all Identity types
/// (UserManager, ApplicationUser, ApplicationRole) so the Application
/// layer doesn't need to reference them.
/// </summary>
public class AuthTokenIssuer : IAuthTokenIssuer
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IJwtService _jwt;
    private readonly IDateTimeProvider _clock;
    private readonly JwtSettings _settings;

    public AuthTokenIssuer(
        UserManager<ApplicationUser> users,
        IJwtService jwt,
        IDateTimeProvider clock,
        JwtSettings settings)
    {
        _users = users;
        _jwt = jwt;
        _clock = clock;
        _settings = settings;
    }

    public async Task<LoginResultDto> AuthenticateAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await _users.FindByEmailAsync(email);
        if (user is null || !await _users.CheckPasswordAsync(user, password))
            throw new AuthenticationException("Invalid email or password.");

        return await IssueAndPersistAsync(user, cancellationToken);
    }

    public async Task<LoginResultDto> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var match = _users.Users
            .Where(u => u.RefreshToken == refreshToken)
            .FirstOrDefault();

        if (match is null)
            throw new AuthenticationException("Refresh token is invalid.");

        if (match.RefreshTokenExpiry is null || match.RefreshTokenExpiry <= _clock.UtcNow.UtcDateTime)
            throw new AuthenticationException("Refresh token has expired.");

        return await IssueAndPersistAsync(match, cancellationToken);
    }

    /// <summary>
    /// Shared issuance + persistence. Rotates the refresh token on the
    /// user row, signs a new access token, returns the pair.
    /// </summary>
    private async Task<LoginResultDto> IssueAndPersistAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var roleNames = await _users.GetRolesAsync(user);
        var roles = roleNames.Select(Enum.Parse<UserRole>).ToArray();

        var issued = _jwt.IssueAccessToken(user.Id, roles);
        var refreshToken = _jwt.GenerateRefreshToken();
        var refreshExpiry = (_clock.UtcNow + _settings.RefreshTokenLifetime).UtcDateTime;

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = refreshExpiry;
        var updateResult = await _users.UpdateAsync(user);
        if (!updateResult.Succeeded)
            throw new AuthenticationException(
                $"Failed to persist refresh token: {string.Join("; ", updateResult.Errors.Select(e => e.Description))}");

        return new LoginResultDto(
            AccessToken: issued.Token,
            RefreshToken: refreshToken,
            AccessTokenExpiresAt: issued.ExpiresAt,
            UserId: user.Id,
            Email: user.Email ?? string.Empty,
            // Pass D: LoginResultDto.Roles is string on the wire; the
            // enum stays internal to the issuer + JWT signing path.
            Roles: roles.Select(r => r.ToString()).ToArray());
    }
}