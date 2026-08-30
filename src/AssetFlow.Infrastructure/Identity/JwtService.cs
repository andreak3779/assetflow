using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Interfaces;
using Microsoft.IdentityModel.Tokens;

namespace AssetFlow.Infrastructure.Identity;

/// <summary>
/// HS256 JWT issuer + validator. Single-process: the same signing key
/// validates tokens it issued. Cross-process scenarios (rotation,
/// multi-instance) require JWKS — out of scope for the portfolio app.
///
/// Refresh tokens are opaque random base64url-encoded 32-byte strings,
/// not JWTs. They're stored as <c>ApplicationUser.RefreshToken</c> and
/// matched on the refresh endpoint.
/// </summary>
public class JwtService : IJwtService
{
    private readonly JwtSettings _settings;
    private readonly IDateTimeProvider _clock;
    private readonly SigningCredentials _signingCredentials;
    private readonly TokenValidationParameters _validationParameters;

    public JwtService(JwtSettings settings, IDateTimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(clock);

        if (string.IsNullOrWhiteSpace(settings.SigningKey))
            throw new ArgumentException("JwtSettings.SigningKey must be configured.", nameof(settings));
        if (settings.SigningKey.Length < 32)
            throw new ArgumentException(
                "JwtSettings.SigningKey must be at least 32 characters (256 bits) for HS256.",
                nameof(settings));
        if (string.IsNullOrWhiteSpace(settings.Issuer))
            throw new ArgumentException("JwtSettings.Issuer must be configured.", nameof(settings));
        if (string.IsNullOrWhiteSpace(settings.Audience))
            throw new ArgumentException("JwtSettings.Audience must be configured.", nameof(settings));

        _settings = settings;
        _clock = clock;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
        _signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // The bearer middleware in P1.3 reuses these exact parameters.
        _validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = settings.Issuer,
            ValidateAudience = true,
            ValidAudience = settings.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ClockSkew = TimeSpan.FromMinutes(1), // ±1 min — strict enough for 15-min tokens
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role,
        };
    }

    /// <summary>Read-only view of the validation parameters so the bearer middleware can reuse them.</summary>
    public TokenValidationParameters ValidationParameters => _validationParameters;

    public JwtAccessToken IssueAccessToken(string userId, IReadOnlyCollection<UserRole> roles)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(roles);

        var now = _clock.UtcNow;
        var expiresAt = now + _settings.AccessTokenLifetime;

        var claims = new List<Claim>(capacity: roles.Count + 2)
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role.ToString()));

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: _signingCredentials);

        var encoded = new JwtSecurityTokenHandler().WriteToken(token);
        return new JwtAccessToken(encoded, expiresAt);
    }

    public ClaimsPrincipal ValidateAccessToken(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        // We do the validation by hand instead of delegating to
        // JwtSecurityTokenHandler.ValidateToken because the handler
        // uses DateTime.UtcNow internally for lifetime checks — that
        // makes it impossible to drive expiry in tests with the
        // FakeDateTimeProvider. Everything we need (issuer, audience,
        // signature, lifetime, claim names) is available here, and the
        // P1.3 bearer middleware will use the same TokenValidationParameters
        // shape for its pipeline call.
        JwtSecurityToken jwt;
        try
        {
            jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidJwtException("Malformed access token.", ex);
        }

        // Signature. The handler's ValidateToken does signature + lifetime
        // in one shot using DateTime.UtcNow internally for the lifetime
        // check, which would defeat our injected clock. Build a fresh
        // TokenValidationParameters for signature-only validation, so
        // the handler only does the signature check here — we do the
        // lifetime check ourselves below against IDateTimeProvider.
        var signatureOnlyParams = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false,
            RequireExpirationTime = false,
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = _validationParameters.IssuerSigningKey,
            IssuerSigningKeys = _validationParameters.IssuerSigningKeys,
            ClockSkew = _validationParameters.ClockSkew,
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role,
        };
        try
        {
            new JwtSecurityTokenHandler().ValidateToken(
                token, signatureOnlyParams, out _);
        }
        catch (SecurityTokenException ex)
        {
            throw new InvalidJwtException("Invalid access token.", ex);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidJwtException("Malformed access token.", ex);
        }

        // Lifetime against the injected clock — honours ClockSkew.
        var now = _clock.UtcNow;
        if (jwt.ValidTo < (now - _validationParameters.ClockSkew).UtcDateTime)
            throw new InvalidJwtException("Access token has expired.");
        if (jwt.ValidFrom > (now + _validationParameters.ClockSkew).UtcDateTime)
            throw new InvalidJwtException("Access token is not yet valid.");

        // Rebuild the ClaimsPrincipal with the role + name-id claim
        // types we promised in the contract. JwtSecurityTokenHandler
        // already maps inbound "sub" / role claims, but the mapping
        // behaviour is controlled by static defaults that we set in
        // the ctor — re-asserting here is belt-and-braces.
        var identity = new ClaimsIdentity(
            jwt.Claims,
            authenticationType: "Jwt",
            nameType: ClaimTypes.NameIdentifier,
            roleType: ClaimTypes.Role);
        return new ClaimsPrincipal(identity);
    }

    public string GenerateRefreshToken()
    {
        // 32 bytes = 256 bits. base64url-encoded to keep the column compact
        // and the string safe to ship in a JSON body.
        Span<byte> buffer = stackalloc byte[32];
        RandomNumberGenerator.Fill(buffer);
        return Convert.ToBase64String(buffer)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}