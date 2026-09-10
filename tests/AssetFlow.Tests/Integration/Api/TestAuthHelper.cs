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
/// Shared helper for role-based authentication in the controller
/// integration tests. Each call seeds a user with the requested role,
/// logs them in, and returns an <see cref="HttpClient"/> with the
/// resulting Bearer token attached.
///
/// Usage:
/// <code>
///   var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Employee);
///   var resp = await client.GetAsync("/api/dashboard/summary");
/// </code>
///
/// The user is created lazily (the test fixture persists across the
/// class) so subsequent calls in the same fixture are no-ops.
/// </summary>
internal static class TestAuthHelper
{
    private const string Password = "AssetFlow-Test-Password-2026!";

    public static async Task<HttpClient> CreateClientAsAsync(
        AssetFlowApiFactory factory,
        UserRole role,
        string? emailOverride = null,
        Guid? employeeId = null)
    {
        var email = emailOverride ?? $"{role.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}@assetflow-tests.example.com";
        var userId = await SeedUserAsync(factory, email, role, employeeId);

        var client = factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto(email, Password));
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK,
            $"test bootstrap: {role} login must succeed; check SeedUserAsync.");

        var tokens = await loginResp.Content.ReadJsonAsync<LoginResultDto>();
        tokens.Should().NotBeNull();
        tokens!.AccessToken.Should().NotBeNullOrEmpty();
        tokens.Roles.Should().Contain(role.ToString());

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return client;
    }

    private static async Task<string> SeedUserAsync(
        AssetFlowApiFactory factory,
        string email,
        UserRole role,
        Guid? employeeId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        var roleName = role.ToString(); // matches UserRoleNames constants
        if (!await roles.RoleExistsAsync(roleName))
            await roles.CreateAsync(new ApplicationRole { Name = roleName });

        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
            return existing.Id;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            EmployeeId = employeeId, // P3.2/C7: links the Identity user to an Employee row
        };
        var createResult = await users.CreateAsync(user, Password);
        createResult.Succeeded.Should().BeTrue(
            "test user creation must succeed: " + string.Join("; ", createResult.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(user, roleName);
        return user.Id;
    }
}
