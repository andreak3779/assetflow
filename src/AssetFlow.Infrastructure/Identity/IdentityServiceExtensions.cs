using AssetFlow.Application.Abstractions;
using AssetFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace AssetFlow.Infrastructure.Identity;

/// <summary>
/// Wires ASP.NET Core Identity (Core, no UI), the four
/// <see cref="AssetFlow.Domain.Enums.UserRole"/> roles, the EF Core store
/// against <see cref="AssetFlowDbContext"/>, and the JWT issuer/bearer
/// pair. Called from <c>InfrastructureServiceExtensions</c> so the API
/// host gets all infrastructure in a single call.
/// </summary>
public static class IdentityServiceExtensions
{
    /// <summary>
    /// Register the Identity core + roles + EF store. Does NOT register
    /// the JWT bearer middleware or <see cref="IJwtService"/> — those
    /// are API-host concerns because the JWT options need an
    /// <c>IConfiguration</c> for the signing key. Call this from
    /// Infrastructure; call <see cref="AddJwtAuthentication"/> from the
    /// API host.
    /// </summary>
    public static IServiceCollection AddAssetFlowIdentity(this IServiceCollection services)
    {
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                // Portfolio defaults — tight enough to be defensible, lax
                // enough not to fight developers during local dev.
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 4;
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedAccount = false; // dev only
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<ApplicationRole>()
            // P1.1: Identity stores point at AssetFlowIdentityDbContext
            // (SQLite), not the Cosmos-backed AssetFlowDbContext. The
            // Cosmos provider rejects Identity's ConcurrencyStamp
            // property as a concurrency token (only _etag is allowed),
            // so the Identity schema must live on a relational store.
            .AddEntityFrameworkStores<AssetFlowIdentityDbContext>()
            .AddSignInManager()
            .AddUserManager<UserManager<ApplicationUser>>()
            .AddRoleManager<RoleManager<ApplicationRole>>();

        // P1.4: shared token-issuer service used by Login + Refresh handlers.
        services.AddScoped<IAuthTokenIssuer, AuthTokenIssuer>();

        // P1.5: IHttpContextAccessor is the bridge from a request handler
        // back to the HttpContext. Required by CurrentUserService to read
        // claims populated by the JWT bearer middleware.
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, CurrentUserService>();

        return services;
    }

    /// <summary>
    /// Register the JWT bearer middleware + <see cref="IJwtService"/> +
    /// authorization policies. Called from the API host's Program.cs
    /// because the JWT settings come from the host's configuration.
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        JwtSettings jwtSettings)
    {
        ArgumentNullException.ThrowIfNull(jwtSettings);

        // Register the issuer + validator. Singleton — the same instance
        // services both the login endpoint (issues) and the bearer
        // middleware (validates) so they share the exact signing key.
        services.AddSingleton(jwtSettings);
        services.AddSingleton<IJwtService, JwtService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Build a JwtService instance to get the canonical
                // ValidationParameters. Cheap — only happens once at
                // host startup.
                var signingKey = new SymmetricSecurityKey(
                    System.Text.Encoding.UTF8.GetBytes(jwtSettings.SigningKey));
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier,
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role,
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.AdminOnly, p =>
                p.RequireRole(UserRoleNames.Admin));
            options.AddPolicy(AuthorizationPolicies.ManagerOrAbove, p =>
                p.RequireRole(UserRoleNames.Admin, UserRoleNames.Manager));
            options.AddPolicy(AuthorizationPolicies.AdminOrAuditor, p =>
                p.RequireRole(UserRoleNames.Admin, UserRoleNames.Auditor));
            options.AddPolicy(AuthorizationPolicies.Authenticated, p =>
                p.RequireAuthenticatedUser());
        });

        return services;
    }
}