using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssetFlow.Application.Dtos;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.Identity;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// P0.6: the happy-path assign→return round-trip through real HTTP.
/// Boots the API in-process via <see cref="AssetFlowApiFactory"/>, seeds a
/// category + asset + employee directly via the DbContext (skips the
/// CreateAssetHandler to avoid the duplicate-tag race), then exercises
/// the controller endpoints end-to-end.
///
/// P1.5+P1.6: every endpoint under /api/assets now requires authentication
/// (default [Authorize] for reads, AdminOnly for writes, ManagerOrAbove
/// for assign/return). Tests login via /api/auth/login and attach the
/// resulting Bearer token. The admin user is created on-demand (same
/// pattern as AuthControllerIntegrationTests).
/// </summary>
public class AssetsControllerIntegrationTests : IClassFixture<AssetFlowApiFactory>
{
    private const string AdminEmail = "alice-admin@assetflow-tests.example.com";
    private const string AdminPassword = "AssetFlow-Test-Password-2026!";

    private readonly AssetFlowApiFactory _factory;

    public AssetsControllerIntegrationTests(AssetFlowApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Assign_then_Return_should_round_trip_through_http()
    {
        // Arrange — seed via the DbContext. The factory's service provider
        // exposes the same AssetFlowDbContext the controllers use.
        Guid assetId, employeeId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

            var category = Category.Create("API Test Cat", "for tests");
            db.Categories.Add(category);
            await db.SaveChangesAsync();

            var asset = Asset.Create(
                AssetTag.Create("AST-77001"),
                "API Round-Trip Laptop",
                vendorId: null,
                categoryId: category.Id);
            db.Assets.Add(asset);

            var employee = Employee.Create(
                "Alice",
                "Anderson",
                "alice@example.com",
                EmployeeNumber.Create("EMP-77001"));
            db.Employees.Add(employee);
            await db.SaveChangesAsync();

            assetId = asset.Id;
            employeeId = employee.Id;
        }

        var client = await CreateAuthenticatedClientAsync();

        // Act 1: assign. The new contract: body only carries EmployeeId;
        // the operator user id is resolved from the JWT claim.
        var assignResponse = await client.PostAsJsonAsync(
            $"/api/assets/{assetId}/assign",
            new { employeeId });

        assignResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var assignBody = await assignResponse.Content.ReadFromJsonAsync<AssignResponse>();
        assignBody!.AssignmentId.Should().NotBeEmpty();

        // The asset should now be Assigned in the database, stamped with the
        // admin's user id (from the JWT), not the body.
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var asset = await db.Assets.SingleAsync(a => a.Id == assetId);
            asset.Status.Should().Be(AssetStatus.Assigned);
            asset.AssignedToEmployeeId.Should().Be(employeeId);

            var assignment = await db.AssetAssignments.SingleAsync(a => a.Id == assignBody.AssignmentId);
            assignment.IsActive.Should().BeTrue();
            assignment.EmployeeId.Should().Be(employeeId);
            assignment.AssignedByUserId.Should().NotBeNullOrEmpty();
        }

        // Act 2: return — no body at all, operator id from JWT.
        var returnResponse = await client.PostAsync($"/api/assets/{assetId}/return", content: null);
        returnResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // The asset should be back to Available; the assignment closed.
        await using (var scope2 = _factory.Services.CreateAsyncScope())
        {
            var db = scope2.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var asset = await db.Assets.SingleAsync(a => a.Id == assetId);
            asset.Status.Should().Be(AssetStatus.Available);
            asset.AssignedToEmployeeId.Should().BeNull();

            var assignment = await db.AssetAssignments.SingleAsync(a => a.Id == assignBody.AssignmentId);
            assignment.IsActive.Should().BeFalse();
            assignment.ReturnedAt.Should().NotBeNull();
            assignment.ReturnedByUserId.Should().NotBeNullOrEmpty();
        }
    }

    [Fact]
    public async Task List_assets_without_bearer_should_return_401()
    {
        // P1.6: default [Authorize] on the controller.
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/assets?pageNumber=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task List_assets_with_bearer_should_return_paged_result()
    {
        var client = await CreateAuthenticatedClientAsync();
        var response = await client.GetAsync("/api/assets?pageNumber=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedAssets>();
        body.Should().NotBeNull();
        // Don't assert a specific count: this test shares the IClassFixture
        // with Assign_then_Return and Create_with_duplicate_tag, both of
        // which seed assets. Pre-P1.5 the test asserted ==0 and passed by
        // accident depending on xUnit's per-class ordering — a flaky
        // assertion masked by [Authorize] previously hiding all writes.
        body!.TotalCount.Should().BeGreaterThanOrEqualTo(0);
        body.Items.Should().NotBeNull();
    }

    [Fact]
    public async Task Get_by_id_with_unknown_id_and_bearer_should_return_404()
    {
        var client = await CreateAuthenticatedClientAsync();
        var response = await client.GetAsync($"/api/assets/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_with_duplicate_tag_and_bearer_should_return_409()
    {
        // Seed one asset
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var category = Category.Create("Dup Cat", "for tests");
            db.Categories.Add(category);
            await db.SaveChangesAsync();
            db.Assets.Add(Asset.Create(AssetTag.Create("AST-77002"), "First", null, category.Id));
            await db.SaveChangesAsync();
        }

        var client = await CreateAuthenticatedClientAsync();
        var response = await client.PostAsJsonAsync("/api/assets", new
        {
            Dto = new
            {
                tag = "AST-77002",
                name = "Second",
                categoryId = Guid.NewGuid(),
                vendorId = (Guid?)null,
                serialNumber = (string?)null,
                model = (string?)null,
                description = (string?)null,
                purchaseDate = (DateTimeOffset?)null,
                purchaseCost = (decimal?)null,
                warrantyExpiry = (DateOnly?)null,
                notes = (string?)null
            }
        });

        // P0.4: duplicate tag is 409 Conflict via DuplicateAssetTagException
        // → DomainException → ExceptionMiddleware. P1.6: caller must be an
        // Admin; the bearer token is from SeedAdminUserAsync so this passes
        // the policy check and reaches the handler.
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Assign_without_bearer_should_return_401()
    {
        // P1.6: even an anonymous attacker hitting the endpoint must get 401,
        // not 403, so we exercise the missing-credentials path explicitly.
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            $"/api/assets/{Guid.NewGuid()}/assign",
            new { employeeId = Guid.NewGuid() });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // --- Test helpers ---

    /// <summary>
    /// Seeds the Admin role + a known admin user, logs them in, and
    /// returns an <see cref="HttpClient"/> pre-configured with a valid
    /// Bearer token. Caller disposes via the factory's <c>CreateClient</c>
    /// lifetime.
    /// </summary>
    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        await SeedAdminUserAsync();

        var client = _factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto(AdminEmail, AdminPassword));
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK,
            "test bootstrap: admin login must succeed; check SeedAdminUserAsync.");

        var tokens = await loginResp.Content.ReadFromJsonAsync<LoginResultDto>();
        tokens.Should().NotBeNull();
        tokens!.AccessToken.Should().NotBeNullOrEmpty();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return client;
    }

    private async Task SeedAdminUserAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        // Idempotent — the role and user survive across tests in the same fixture.
        if (!await roles.RoleExistsAsync(UserRoleNames.Admin))
            await roles.CreateAsync(new ApplicationRole { Name = UserRoleNames.Admin });

        if (await users.FindByEmailAsync(AdminEmail) is not null)
            return;

        var user = new ApplicationUser
        {
            UserName = AdminEmail,
            Email = AdminEmail,
            EmailConfirmed = true,
        };
        var createResult = await users.CreateAsync(user, AdminPassword);
        createResult.Succeeded.Should().BeTrue(
            "test user creation must succeed: " + string.Join("; ", createResult.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(user, UserRoleNames.Admin);
    }

    // --- Wire-format envelopes (match the AssetsController shapes) ---

    private record AssignResponse(Guid AssignmentId);
    private record PagedAssets(IReadOnlyList<object> Items, int TotalCount, int PageNumber, int PageSize);
}