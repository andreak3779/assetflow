using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Interfaces;
using AssetFlow.Infrastructure.DateTimeProvider;
using AssetFlow.Infrastructure.Identity;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AssetFlow.Tests.Unit.Infrastructure;

/// <summary>
/// P1.3: DI smoke tests for <see cref="IdentityServiceExtensions"/>.
/// Builds a service collection, calls the registration helpers,
/// and asserts the resulting services + auth options + policies resolve
/// correctly. No HTTP, no DbContext — this is the fastest proof that
/// the wiring works.
/// </summary>
public class IdentityServiceExtensionsTests
{
    private static JwtSettings TestSettings() => new()
    {
        Issuer = "assetflow-tests",
        Audience = "assetflow-test-client",
        SigningKey = "test-signing-key-must-be-at-least-32-bytes-for-hs256!!",
        AccessTokenLifetime = TimeSpan.FromMinutes(15),
        RefreshTokenLifetime = TimeSpan.FromDays(7),
    };

    /// <summary>
    /// JwtService depends on IDateTimeProvider; the test infra needs to
    /// supply it. The infrastructure registration uses SystemDateTimeProvider
    /// (singleton); we mirror that.
    /// </summary>
    private static IServiceCollection AddJwtAuthWithClock(IServiceCollection services, JwtSettings settings)
    {
        services.AddSingleton<IDateTimeProvider>(new SystemDateTimeProvider());
        services.AddJwtAuthentication(settings);
        return services;
    }

    [Fact]
    public void AddJwtAuthentication_ShouldRegisterIJwtService_AsSingleton()
    {
        var services = new ServiceCollection();
        AddJwtAuthWithClock(services, TestSettings());

        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IJwtService));
        descriptor.Should().NotBeNull();
        descriptor!.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddJwtAuthentication_ShouldConfigureJwtBearer_WithCorrectIssuerAndAudience()
    {
        var services = new ServiceCollection();
        AddJwtAuthWithClock(services, TestSettings());

        // Force resolution so JwtBearerOptions is actually built.
        var sp = services.BuildServiceProvider();
        var options = sp.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
                       .Get(JwtBearerDefaults.AuthenticationScheme);

        options.TokenValidationParameters.ValidIssuer.Should().Be("assetflow-tests");
        options.TokenValidationParameters.ValidAudience.Should().Be("assetflow-test-client");
        options.TokenValidationParameters.ValidateIssuer.Should().BeTrue();
        options.TokenValidationParameters.ValidateAudience.Should().BeTrue();
        options.TokenValidationParameters.ValidateLifetime.Should().BeTrue();
        options.TokenValidationParameters.ValidateIssuerSigningKey.Should().BeTrue();
    }

    [Fact]
    public void AddJwtAuthentication_ShouldRegisterAllFourAuthorizationPolicies()
    {
        var services = new ServiceCollection();
        AddJwtAuthWithClock(services, TestSettings());
        // Authorization services are added implicitly when we read the
        // authorization options — make sure the policy names resolve.
        services.AddAuthorization();
        var sp = services.BuildServiceProvider();

        var authOptions = sp.GetRequiredService<IOptions<AuthorizationOptions>>().Value;

        authOptions.GetPolicy(AuthorizationPolicies.AdminOnly).Should().NotBeNull();
        authOptions.GetPolicy(AuthorizationPolicies.ManagerOrAbove).Should().NotBeNull();
        authOptions.GetPolicy(AuthorizationPolicies.AdminOrAuditor).Should().NotBeNull();
        authOptions.GetPolicy(AuthorizationPolicies.Authenticated).Should().NotBeNull();
    }

    [Fact]
    public void AddJwtAuthentication_ShouldThrow_WhenSettingsAreNull()
    {
        var services = new ServiceCollection();
        Action act = () => services.AddJwtAuthentication(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddJwtAuthentication_ResolvingIJwtServiceTwice_ShouldReturnSameInstance()
    {
        var services = new ServiceCollection();
        AddJwtAuthWithClock(services, TestSettings());
        var sp = services.BuildServiceProvider();

        var first = sp.GetRequiredService<IJwtService>();
        var second = sp.GetRequiredService<IJwtService>();

        first.Should().BeSameAs(second);
    }

    [Fact]
    public void AddJwtAuthentication_ResolvedJwtService_ShouldIssueAndValidateToken()
    {
        // Smoke test that the DI-registered IJwtService is functional.
        // The two halves (sign + validate) share the singleton instance
        // and therefore the same signing key.
        var services = new ServiceCollection();
        AddJwtAuthWithClock(services, TestSettings());
        var sp = services.BuildServiceProvider();

        var jwt = sp.GetRequiredService<IJwtService>();
        var issued = jwt.IssueAccessToken("user-1", new[] { UserRole.Admin });
        var principal = jwt.ValidateAccessToken(issued.Token);

        principal.Identity!.Name.Should().Be("user-1");
        principal.IsInRole(UserRoleNames.Admin).Should().BeTrue();
    }
}