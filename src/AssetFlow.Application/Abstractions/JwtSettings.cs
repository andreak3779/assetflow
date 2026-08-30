namespace AssetFlow.Application.Abstractions;

/// <summary>
/// JWT configuration. Bound from <c>appsettings.json</c> via the
/// <c>Jwt</c> section in <c>AssetFlow.API/Program.cs</c>. Lives in the
/// Application layer because both <see cref="IJwtService"/> (issuer)
/// and the JWT bearer middleware (P1.3, validator) need it.
/// </summary>
public sealed class JwtSettings
{
    /// <summary>Issuer claim (<c>iss</c>). For local dev: <c>assetflow-dev</c>.</summary>
    public string Issuer { get; init; } = string.Empty;

    /// <summary>Audience claim (<c>aud</c>). For local dev: <c>assetflow-ui</c>.</summary>
    public string Audience { get; init; } = string.Empty;

    /// <summary>
    /// Symmetric signing key. Must be at least 32 bytes (256 bits) for HS256.
    /// For local dev, a long random string committed to <c>appsettings.Development.json</c>
    /// is acceptable (the running surface is localhost). Production must
    /// load this from Key Vault or the user-secrets store.
    /// </summary>
    public string SigningKey { get; init; } = string.Empty;

    /// <summary>Access-token lifetime. Defaults to 15 minutes.</summary>
    public TimeSpan AccessTokenLifetime { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>Refresh-token lifetime. Defaults to 7 days.</summary>
    public TimeSpan RefreshTokenLifetime { get; init; } = TimeSpan.FromDays(7);
}