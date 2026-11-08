using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssetFlow.Application.Dtos;
using AssetFlow.Infrastructure.Data;
using FluentAssertions;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// P3.7 / Issue 3 — end-to-end proof that the seeded Identity users can
/// actually sign in through the real HTTP login endpoint.
///
/// <para>
/// The unit-level <see cref="SeedUsersHostedServiceTests"/> prove the
/// seed creates users and links them to Employee rows. This test closes
/// the last mile: that the documented credentials work against
/// <c>POST /api/auth/login</c>, that the issued token carries the right
/// roles, and that the seeded Employee link makes the role-scoped
/// dashboard resolve a real scope instead of <c>"unknown"</c>.
/// </para>
///
/// <para>
/// This is the test that would have caught the original bug: without a
/// user seed there was no credential to log in with at all, and even a
/// hand-created account resolved scope "unknown" because it had no
/// Employee link.
/// </para>
/// </summary>
public class SeededAuthIntegrationTests : IClassFixture<SeededAuthIntegrationTests.SeededApiFactory>
{
    private readonly SeededApiFactory _factory;

    public SeededAuthIntegrationTests(SeededApiFactory factory) => _factory = factory;

    /// <summary>
    /// A factory that KEEPS the seed hosted services, so the host boots
    /// with the seeded reference data and seeded users — exactly what a
    /// developer's local <c>dotnet run</c> produces.
    /// </summary>
    public sealed class SeededApiFactory : AssetFlowApiFactory
    {
        protected override bool StripSeedServices => false;
    }

    [Fact]
    public async Task Login_WithSeededAdminCredentials_ShouldReturnTokensAndRoles()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "alice.anderson@assetflow.example.com",
            password = SeedUsersHostedService.DefaultSeedPassword,
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK,
            "the seeded credentials must work against the real login endpoint");

        var result = await response.Content.ReadJsonAsync<LoginResultDto>();
        result.Should().NotBeNull();
        result!.AccessToken.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.Roles.Should().Contain("Admin");
    }

    [Fact]
    public async Task Login_WithSeededManagerCredentials_ShouldReturnManagerRole()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "bob.brown@assetflow.example.com",
            password = SeedUsersHostedService.DefaultSeedPassword,
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadJsonAsync<LoginResultDto>();
        result.Should().NotBeNull();
        result!.Roles.Should().Contain("Manager");
    }

    [Fact]
    public async Task Dashboard_WithSeededAdminToken_ShouldResolveScopeAll()
    {
        // The Employee link is what makes the scope resolvable. Without
        // it the handler returns zeros with scope "unknown" — which is
        // what the P4 dashboard renders as an error placeholder.
        var client = _factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "alice.anderson@assetflow.example.com",
            password = SeedUsersHostedService.DefaultSeedPassword,
        });
        var tokens = await login.Content.ReadJsonAsync<LoginResultDto>();
        tokens.Should().NotBeNull();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        var response = await client.GetAsync("/api/dashboard/summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var summary = await response.Content.ReadJsonAsync<DashboardSummaryDto>();
        summary.Should().NotBeNull();
        summary!.Scope.Should().Be("all");
    }

    [Fact]
    public async Task Dashboard_WithSeededEmployeeToken_ShouldResolveScopeSelf()
    {
        // Carlos is a plain Employee — his scope must be "self", not
        // "unknown", which proves the Employee link resolves through the
        // cross-store Identity -> Employee bridge.
        var client = _factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "carlos.cruz@assetflow.example.com",
            password = SeedUsersHostedService.DefaultSeedPassword,
        });
        var tokens = await login.Content.ReadJsonAsync<LoginResultDto>();
        tokens.Should().NotBeNull();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        var response = await client.GetAsync("/api/dashboard/summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var summary = await response.Content.ReadJsonAsync<DashboardSummaryDto>();
        summary.Should().NotBeNull();
        summary!.Scope.Should().Be("self");
    }

    [Fact]
    public async Task AssignmentsByDepartment_WithSeededAdminToken_ShouldReportHeadcount()
    {
        // The seeded org structure (Alice -> Engineering, Diana ->
        // Operations) must produce non-zero headcounts. This is the
        // report that was silently empty while Employee.DepartmentId
        // went unwired by the seed.
        var client = _factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "alice.anderson@assetflow.example.com",
            password = SeedUsersHostedService.DefaultSeedPassword,
        });
        var tokens = await login.Content.ReadJsonAsync<LoginResultDto>();
        tokens.Should().NotBeNull();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        var response = await client.GetAsync("/api/reports/assignments-by-department");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = await response.Content.ReadJsonAsync<AssignmentsByDepartmentReportDto>();
        report.Should().NotBeNull();

        report!.Rows.Should().NotBeEmpty();
        report.Rows.Should().Contain(r => r.Headcount > 0,
            "the seeded employees must be counted against their departments");
    }
}
