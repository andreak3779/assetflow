using System.Net;
using System.Net.Http.Json;
using AssetFlow.Application.Dtos;
using AssetFlow.Domain.Enums;
using FluentAssertions;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// End-to-end coverage for <c>EmployeesController</c>'s onboarding
/// endpoint (<c>POST /api/employees</c>).
///
/// The endpoint is the only way to add an employee outside the seed, so
/// the tests cover the happy path (201 + the employee shows up in
/// <c>GET /api/employees</c>), the validator's rejection of a malformed
/// employee number (400), the rejection of a blank first name (400), the
/// Admin-only policy (403), and the current behaviour for a duplicate
/// employee number.
/// </summary>
public class EmployeesControllerIntegrationTests : IClassFixture<AssetFlowApiFactory>
{
    private readonly AssetFlowApiFactory _factory;

    public EmployeesControllerIntegrationTests(AssetFlowApiFactory factory) => _factory = factory;

    // ---------- POST /api/employees ----------

    [Fact]
    public async Task Create_AsAdmin_ShouldReturn201AndAppearInEmployeeList()
    {
        // Arrange — a unique employee number for this test.
        var employeeNumber = UniqueEmployeeNumber();
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);

        // Act
        var resp = await client.PostAsJsonAsync("/api/employees", new
        {
            employeeNumber,
            firstName = "Ada",
            lastName = "Lovelace",
            email = $"ada.lovelace.{employeeNumber}@assetflow-tests.example.com"
        });

        // Assert — 201 with the new employee's id.
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = await resp.Content.ReadJsonAsync<Guid>();
        id.Should().NotBe(Guid.Empty);

        // The new employee shows up in the list endpoint.
        var listResp = await client.GetAsync("/api/employees");
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var employees = await listResp.Content.ReadJsonAsync<IReadOnlyList<EmployeeDto>>();
        employees.Should().NotBeNull();

        var created = employees!.Single(e => e.Id == id);
        created.FirstName.Should().Be("Ada");
        created.LastName.Should().Be("Lovelace");
        created.Email.Should().Be($"ada.lovelace.{employeeNumber}@assetflow-tests.example.com");
    }

    [Fact]
    public async Task Create_WithInvalidEmployeeNumber_ShouldReturn400()
    {
        // Arrange
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);

        // Act — "BAD-NUMBER" does not match ^EMP-\d{5}$.
        var resp = await client.PostAsJsonAsync("/api/employees", new
        {
            employeeNumber = "BAD-NUMBER",
            firstName = "Bad",
            lastName = "Number",
            email = "bad.number@assetflow-tests.example.com"
        });

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithEmptyFirstName_ShouldReturn400()
    {
        // Arrange
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);

        // Act
        var resp = await client.PostAsJsonAsync("/api/employees", new
        {
            employeeNumber = UniqueEmployeeNumber(),
            firstName = "",
            lastName = "Nameless",
            email = "nameless@assetflow-tests.example.com"
        });

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_AsEmployee_ShouldReturn403()
    {
        // Arrange
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Employee);

        // Act
        var resp = await client.PostAsJsonAsync("/api/employees", new
        {
            employeeNumber = UniqueEmployeeNumber(),
            firstName = "Nope",
            lastName = "NotAllowed",
            email = "nope.notallowed@assetflow-tests.example.com"
        });

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_WithDuplicateEmployeeNumber_ShouldReturn201_DuplicateIsNotEnforced()
    {
        // Arrange — create the first employee with a given number.
        var employeeNumber = UniqueEmployeeNumber();
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);

        var first = await client.PostAsJsonAsync("/api/employees", new
        {
            employeeNumber,
            firstName = "First",
            lastName = "Holder",
            email = $"first.{employeeNumber}@assetflow-tests.example.com"
        });
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        // Act — reuse the same employee number.
        var second = await client.PostAsJsonAsync("/api/employees", new
        {
            employeeNumber,
            firstName = "Second",
            lastName = "Holder",
            email = $"second.{employeeNumber}@assetflow-tests.example.com"
        });

        // Assert — the domain / repository does NOT enforce uniqueness on
        // EmployeeNumber, so the duplicate is accepted (201) and a second
        // row is persisted with the same number.
        second.StatusCode.Should().Be(HttpStatusCode.Created);
        var secondId = await second.Content.ReadJsonAsync<Guid>();
        secondId.Should().NotBe(Guid.Empty);

        var firstId = await first.Content.ReadJsonAsync<Guid>();
        secondId.Should().NotBe(firstId);

        var listResp = await client.GetAsync("/api/employees");
        var employees = await listResp.Content.ReadJsonAsync<IReadOnlyList<EmployeeDto>>();
        employees!.Count(e => e.Id == firstId || e.Id == secondId).Should().Be(2);
    }

    // ---------- helpers ----------

    /// <summary>
    /// Builds a unique, format-valid employee number (EMP-NNNNN) per test
    /// so the shared fixture database never collides across runs.
    /// </summary>
    private static string UniqueEmployeeNumber()
        => $"EMP-{Math.Abs(Guid.NewGuid().GetHashCode()) % 100000:D5}";
}
