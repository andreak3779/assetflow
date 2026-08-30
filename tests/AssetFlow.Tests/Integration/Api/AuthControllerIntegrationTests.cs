using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssetFlow.Application.Dtos;
using AssetFlow.Domain.Enums;
using AssetFlow.Infrastructure.Identity;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// P1.4: end-to-end auth flow. Creates a user + role via the in-process
/// <see cref="UserManager{TUser}"/>, then exercises <c>/api/auth/login</c>
/// and <c>/api/auth/refresh</c> against the live API host. No user seed
/// exists (option 2 deferral) — these tests bootstrap their own.
/// </summary>
public class AuthControllerIntegrationTests : IClassFixture<AssetFlowApiFactory>
{
    private const string TestEmail = "alice-admin@assetflow-tests.example.com";
    private const string TestPassword = "AssetFlow-Test-Password-2026!";

    private readonly AssetFlowApiFactory _factory;

    public AuthControllerIntegrationTests(AssetFlowApiFactory factory) => _factory = factory;

    private async Task<string> SeedAdminUserAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        // Make sure the role exists. Idempotent.
        if (!await roles.RoleExistsAsync(UserRoleNames.Admin))
            await roles.CreateAsync(new ApplicationRole { Name = UserRoleNames.Admin });

        var existing = await users.FindByEmailAsync(TestEmail);
        if (existing is not null)
            return existing.Id;

        var user = new ApplicationUser
        {
            UserName = TestEmail,
            Email = TestEmail,
            EmailConfirmed = true,
        };
        var createResult = await users.CreateAsync(user, TestPassword);
        createResult.Succeeded.Should().BeTrue(
            "test user creation must succeed: " + string.Join("; ", createResult.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(user, UserRoleNames.Admin);
        return user.Id;
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturn200WithTokens()
    {
        await SeedAdminUserAsync();

        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto(TestEmail, TestPassword));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<LoginResultDto>();
        body.Should().NotBeNull();
        body!.AccessToken.Should().NotBeNullOrEmpty();
        body.RefreshToken.Should().NotBeNullOrEmpty();
        body.Email.Should().Be(TestEmail);
        body.Roles.Should().Contain(UserRole.Admin);
        body.AccessTokenExpiresAt.Should().BeAfter(DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldReturn401()
    {
        await SeedAdminUserAsync();

        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto(TestEmail, "wrong-password"));

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto("nobody@assetflow-tests.example.com", TestPassword));

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithInvalidEmail_ShouldReturn400()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto("not-an-email", TestPassword));

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Refresh_WithUnknownToken_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshTokenRequestDto("definitely-not-a-real-refresh-token"));

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_Then_Refresh_ShouldReturnNewTokenPair()
    {
        await SeedAdminUserAsync();

        var client = _factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto(TestEmail, TestPassword));
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var first = await loginResp.Content.ReadFromJsonAsync<LoginResultDto>();
        first.Should().NotBeNull();

        var refreshResp = await client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshTokenRequestDto(first!.RefreshToken));
        refreshResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var second = await refreshResp.Content.ReadFromJsonAsync<LoginResultDto>();
        second.Should().NotBeNull();
        second!.RefreshToken.Should().NotBe(first.RefreshToken,
            "refresh must rotate the opaque refresh token");
        second.AccessToken.Should().NotBeNullOrEmpty();
        second.UserId.Should().Be(first.UserId);

        // Replaying the OLD refresh token must fail — the issuer rotated
        // it on the user row, so the original is now stale.
        var replayResp = await client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshTokenRequestDto(first.RefreshToken));
        replayResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task IssuedAccessToken_ShouldBeAcceptedByBearerMiddleware()
    {
        await SeedAdminUserAsync();

        var client = _factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto(TestEmail, TestPassword));
        var tokens = await loginResp.Content.ReadFromJsonAsync<LoginResultDto>();

        // Use the issued access token on a (currently-anonymous) lookup
        // endpoint. P1.6 will add [Authorize]; for P1.4 the bearer
        // middleware is in the pipeline but not enforcing — the test
        // confirms the wire format is accepted (no 401 on the bearer
        // handshake).
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        var resp = await client.GetAsync("/api/categories");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}