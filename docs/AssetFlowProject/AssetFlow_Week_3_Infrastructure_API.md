# AssetFlow — Week 3
## Infrastructure Complete & API Layer (TDD)
**Phases covered:** Phase 3 (complete) · Phase 4
**Estimated days:** 5

---

## Goal This Week

Finish the Infrastructure layer with integration tests for repositories, then build the entire API test-first using `WebApplicationFactory`. By end of week you have a fully functional, fully tested REST API.

## What You Will Have Built by Friday

- Repository implementations with integration tests using an in-memory database
- `JwtService` with unit tests
- `AssetFlowWebAppFactory` for full HTTP integration tests
- All controllers implemented test-first
- `dotnet test` green across domain, application, and API layers
- Swagger UI live with all endpoints documented

---

## Suggested Daily Rhythm

| Day | Focus |
|---|---|
| Monday | Repository implementations + integration test setup |
| Tuesday | `JwtService` tests → implementation; `WebApplicationFactory` setup |
| Wednesday | `AuthControllerTests` → `AuthController`; `Program.cs` |
| Thursday | `AssetsControllerTests` → `AssetsController` + middleware |
| Friday | Remaining controller tests → controllers; full smoke test |

---

## ✅ Phase 3 (Complete) — Repositories & JWT

### Integration Test Setup for Repositories

Repository tests use the real EF Core provider (in-memory) rather than fakes. This tests the Fluent API mappings, index queries, and LINQ expressions against actual EF Core behaviour.

```csharp
// tests/AssetFlow.Tests/Integration/RepositoryTestBase.cs
public abstract class RepositoryTestBase : IDisposable
{
    protected AssetFlowDbContext Context { get; }

    protected RepositoryTestBase()
    {
        var options = new DbContextOptionsBuilder<AssetFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // unique DB per test class
            .Options;

        Context = new AssetFlowDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose() => Context.Dispose();
}
```

```csharp
// tests/AssetFlow.Tests/Integration/AssetRepositoryTests.cs
public class AssetRepositoryTests : RepositoryTestBase
{
    private readonly AssetRepository _repo;

    public AssetRepositoryTests() => _repo = new AssetRepository(Context);

    [Fact]
    public async Task GetByIdAsync_WhenAssetExists_ShouldReturnWithCategory()
    {
        // Arrange
        var category = Category.Create("Laptop");
        Context.Categories.Add(category);
        var asset = new AssetBuilder().InCategory(category.Id).Build();
        Context.Assets.Add(asset);
        await Context.SaveChangesAsync();

        // Act
        var result = await _repo.GetByIdAsync(asset.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Category.Name.Should().Be("Laptop");
    }

    [Fact]
    public async Task TagExistsAsync_WhenTagExists_ShouldReturnTrue()
    {
        var asset = new AssetBuilder().WithTag("AST-00001").Build();
        Context.Assets.Add(asset);
        await Context.SaveChangesAsync();

        var result = await _repo.TagExistsAsync(AssetTag.Create("AST-00001"));

        result.Should().BeTrue();
    }

    [Fact]
    public async Task TagExistsAsync_WhenTagDoesNotExist_ShouldReturnFalse()
    {
        var result = await _repo.TagExistsAsync(AssetTag.Create("AST-99999"));
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetPagedAsync_WithStatusFilter_ShouldReturnOnlyMatchingAssets()
    {
        var cat = Guid.NewGuid();
        Context.Assets.AddRange(
            new AssetBuilder().WithTag("AST-00001").Build(),  // Available
            new AssetBuilder().WithTag("AST-00002").BuildAssigned()
        );
        await Context.SaveChangesAsync();

        var (items, total) = await _repo.GetPagedAsync(AssetStatus.Available, null, 1, 10);

        total.Should().Be(1);
        items.Should().HaveCount(1);
    }
}
```

```csharp
// tests/AssetFlow.Tests/Integration/AssetAssignmentRepositoryTests.cs
public class AssetAssignmentRepositoryTests : RepositoryTestBase
{
    [Fact]
    public async Task GetActiveByAssetIdAsync_ShouldReturnOnlyActiveAssignment()
    {
        var assetId = Guid.NewGuid();
        var clock = new FakeDateTimeProvider();

        var closed = AssetAssignment.Create(assetId, Guid.NewGuid(), "user-1", clock);
        closed.Close("user-2", clock);

        var active = AssetAssignment.Create(assetId, Guid.NewGuid(), "user-3", clock);

        Context.AssetAssignments.AddRange(closed, active);
        await Context.SaveChangesAsync();

        var repo = new AssetAssignmentRepository(Context);
        var result = await repo.GetActiveByAssetIdAsync(assetId);

        result.Should().NotBeNull();
        result!.AssignedByUserId.Should().Be("user-3");
    }
}
```

### Repository Implementations

- [ ] `AssetRepository.cs` — implement all interface methods with EF Core
- [ ] `AssetAssignmentRepository.cs` — active assignment uses `ReturnedAt == null` filter
- [ ] `EmployeeRepository.cs` — includes `GetDirectReports(managerId)`
- [ ] `VendorRepository.cs`, `CategoryRepository.cs`, `DepartmentRepository.cs`
- [ ] `MaintenanceRecordRepository.cs`, `AssetIssueRepository.cs`
- [ ] `UnitOfWork.cs`

Run repository integration tests: `dotnet test --filter "FullyQualifiedName~Integration"`

### TDD: JWT Service

```csharp
// tests/AssetFlow.Tests/Unit/Infrastructure/JwtServiceTests.cs
public class JwtServiceTests
{
    private readonly IConfiguration _config;
    private readonly JwtService _service;

    public JwtServiceTests()
    {
        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "super-secret-test-key-that-is-at-least-32-chars",
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience"
            })
            .Build();

        _service = new JwtService(_config);
    }

    [Fact]
    public void GenerateAccessToken_ShouldProduceValidJwt()
    {
        var user = new ApplicationUser { Id = "user-1", Email = "test@test.com" };
        var roles = new[] { "Admin" };

        var token = _service.GenerateAccessToken(user, roles);

        token.Should().NotBeNullOrEmpty();
        token.Split('.').Should().HaveCount(3); // header.payload.signature
    }

    [Fact]
    public void GenerateAccessToken_ShouldIncludeRoleClaim()
    {
        var user = new ApplicationUser { Id = "user-1", Email = "test@test.com" };
        var token = _service.GenerateAccessToken(user, new[] { "Manager" });

        var principal = _service.GetPrincipalFromExpiredToken(token);

        principal.Should().NotBeNull();
        principal!.IsInRole("Manager").Should().BeTrue();
    }

    [Fact]
    public void GetPrincipalFromExpiredToken_WithTamperedToken_ShouldReturnNull()
    {
        var result = _service.GetPrincipalFromExpiredToken("this.is.not.a.valid.token");
        result.Should().BeNull();
    }

    [Fact]
    public void GenerateRefreshToken_ShouldProduceUniqueValues()
    {
        var token1 = _service.GenerateRefreshToken();
        var token2 = _service.GenerateRefreshToken();
        token1.Should().NotBe(token2);
    }
}
```

- [ ] Tests written (RED) → `JwtService.cs` implemented (GREEN) → refactor → commit

### Infrastructure DI Registration

```csharp
// src/AssetFlow.Infrastructure/InfrastructureServiceExtensions.cs
public static IServiceCollection AddInfrastructureServices(
    this IServiceCollection services, IConfiguration configuration)
{
    services.AddDbContext<AssetFlowDbContext>(options =>
        options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

    services.AddIdentity<ApplicationUser, IdentityRole>()
        .AddEntityFrameworkStores<AssetFlowDbContext>()
        .AddDefaultTokenProviders();

    services.AddScoped<IAssetRepository, AssetRepository>();
    services.AddScoped<IAssetAssignmentRepository, AssetAssignmentRepository>();
    services.AddScoped<IEmployeeRepository, EmployeeRepository>();
    services.AddScoped<IVendorRepository, VendorRepository>();
    services.AddScoped<ICategoryRepository, CategoryRepository>();
    services.AddScoped<IMaintenanceRecordRepository, MaintenanceRecordRepository>();
    services.AddScoped<IAssetIssueRepository, AssetIssueRepository>();
    services.AddScoped<IUnitOfWork, UnitOfWork>();
    services.AddScoped<IJwtService, JwtService>();
    services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

    return services;
}
```

---

## ✅ Phase 4 — API Layer (TDD)

### WebApplicationFactory Setup

```csharp
// tests/AssetFlow.Tests/Integration/AssetFlowWebAppFactory.cs
public class AssetFlowWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace SQL Server with in-memory database
            var dbDescriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(DbContextOptions<AssetFlowDbContext>));
            if (dbDescriptor != null) services.Remove(dbDescriptor);

            services.AddDbContext<AssetFlowDbContext>(options =>
                options.UseInMemoryDatabase("AssetFlowIntegrationTests"));

            // Replace real time provider with fake
            var clockDescriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(IDateTimeProvider));
            if (clockDescriptor != null) services.Remove(clockDescriptor);
            services.AddSingleton<IDateTimeProvider>(
                new FakeDateTimeProvider());
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
        await db.Database.EnsureCreatedAsync();
        await IntegrationTestSeedData.SeedAsync(db);
    }

    public new Task DisposeAsync() => Task.CompletedTask;

    // Helper: create authenticated HTTP client for a given role
    public HttpClient CreateAuthenticatedClient(string role)
    {
        var client = CreateClient();
        // Seed a test user, log in, attach token
        // (Implementation: call /api/auth/login with seeded credentials)
        return client;
    }
}
```

```csharp
// tests/AssetFlow.Tests/Integration/IntegrationTestSeedData.cs
public static class IntegrationTestSeedData
{
    public static readonly Guid AdminUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    public static readonly Guid EmployeeId  = Guid.Parse("00000000-0000-0000-0000-000000000010");

    public static async Task SeedAsync(AssetFlowDbContext db)
    {
        // Seed deterministic test data — fixed GUIDs so tests can reference them
        var category = Category.Create("Laptop");
        category.GetType().GetProperty("Id")!.SetValue(category,
            Guid.Parse("10000000-0000-0000-0000-000000000001"));
        db.Categories.Add(category);

        // Add roles, users, employees, assets with known IDs
        await db.SaveChangesAsync();
    }
}
```

### Integration Test Base Class

```csharp
// tests/AssetFlow.Tests/Integration/IntegrationTestBase.cs
public abstract class IntegrationTestBase : IClassFixture<AssetFlowWebAppFactory>
{
    protected readonly HttpClient AdminClient;
    protected readonly HttpClient EmployeeClient;
    protected readonly HttpClient AuditorClient;

    protected IntegrationTestBase(AssetFlowWebAppFactory factory)
    {
        AdminClient    = factory.CreateAuthenticatedClient("Admin");
        EmployeeClient = factory.CreateAuthenticatedClient("Employee");
        AuditorClient  = factory.CreateAuthenticatedClient("Auditor");
    }
}
```

---

### TDD: AssetsController

**Write integration tests first — they describe the full HTTP contract:**

```csharp
// tests/AssetFlow.Tests/Integration/Controllers/AssetsControllerTests.cs
public class AssetsControllerTests : IntegrationTestBase
{
    public AssetsControllerTests(AssetFlowWebAppFactory factory)
        : base(factory) { }

    [Fact]
    public async Task GetAll_AsAdmin_ShouldReturn200WithPagedAssets()
    {
        var response = await AdminClient.GetAsync("/api/assets?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedResultDto<AssetDto>>();
        body.Should().NotBeNull();
        body!.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetAll_Unauthenticated_ShouldReturn401()
    {
        var anonClient = new HttpClient();
        var response = await anonClient.GetAsync("/api/assets");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Create_AsAdmin_WithValidPayload_ShouldReturn201WithNewId()
    {
        var dto = new CreateAssetDto("AST-90001", "Integration Test Laptop",
            IntegrationTestSeedData.CategoryId, null, null, null, null, null, null);

        var response = await AdminClient.PostAsJsonAsync("/api/assets", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = await response.Content.ReadFromJsonAsync<Guid>();
        id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Create_AsEmployee_ShouldReturn403()
    {
        var dto = new CreateAssetDto("AST-90002", "Forbidden Laptop",
            IntegrationTestSeedData.CategoryId, null, null, null, null, null, null);

        var response = await EmployeeClient.PostAsJsonAsync("/api/assets", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_AsAuditor_ShouldReturn403()
    {
        var dto = new CreateAssetDto("AST-90003", "Auditor Laptop",
            IntegrationTestSeedData.CategoryId, null, null, null, null, null, null);

        var response = await AuditorClient.PostAsJsonAsync("/api/assets", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_WithInvalidTag_ShouldReturn400WithValidationError()
    {
        var dto = new CreateAssetDto("BADTAG", "Laptop",
            IntegrationTestSeedData.CategoryId, null, null, null, null, null, null);

        var response = await AdminClient.PostAsJsonAsync("/api/assets", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AssignAndReturn_FullCycle_ShouldUpdateStatusCorrectly()
    {
        // Create asset
        var createDto = new CreateAssetDto("AST-88001", "Cycle Test Asset",
            IntegrationTestSeedData.CategoryId, null, null, null, null, null, null);
        var createResponse = await AdminClient.PostAsJsonAsync("/api/assets", createDto);
        var assetId = await createResponse.Content.ReadFromJsonAsync<Guid>();

        // Assign
        var assignDto = new AssignAssetDto(IntegrationTestSeedData.EmployeeId, null);
        var assignResponse = await AdminClient
            .PostAsJsonAsync($"/api/assets/{assetId}/assign", assignDto);
        assignResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify status
        var detailResponse = await AdminClient.GetAsync($"/api/assets/{assetId}");
        var detail = await detailResponse.Content.ReadFromJsonAsync<AssetDetailDto>();
        detail!.Status.Should().Be("Assigned");

        // Return
        var returnResponse = await AdminClient
            .PostAsJsonAsync($"/api/assets/{assetId}/return", new { });
        returnResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify returned status and history
        var finalResponse = await AdminClient.GetAsync($"/api/assets/{assetId}");
        var final = await finalResponse.Content.ReadFromJsonAsync<AssetDetailDto>();
        final!.Status.Should().Be("Available");
        final.RecentHistory.Should().HaveCount(1);
        final.RecentHistory.First().ReturnedAt.Should().NotBeNull();
    }
}
```

Run `dotnet test` — **RED** (no controllers yet). Now implement:

### Controllers (implement after tests are RED)

All controllers follow this pattern — thin dispatch to MediatR, no business logic:

```csharp
// src/AssetFlow.API/Controllers/AssetsController.cs
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AssetsController : ControllerBase
{
    private readonly IMediator _mediator;
    public AssetsController(IMediator mediator) => _mediator = mediator;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] AssetStatus? status,
        [FromQuery] Guid? categoryId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _mediator.Send(
            new GetAssetsQuery(status, categoryId, page, pageSize));
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _mediator.Send(new GetAssetByIdQuery(id));
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] CreateAssetDto dto)
    {
        var id = await _mediator.Send(new CreateAssetCommand(dto, UserId));
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignAssetDto dto)
    {
        var assignmentId = await _mediator.Send(
            new AssignAssetCommand(id, dto.EmployeeId, UserId, dto.Notes));
        return Ok(assignmentId);
    }

    [HttpPost("{id:guid}/return")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Return(Guid id)
    {
        await _mediator.Send(new ReturnAssetCommand(id, UserId));
        return Ok();
    }
}
```

- [ ] `AssetsController` — all actions + integration tests GREEN
- [ ] `AuthController` — login, refresh + integration tests
- [ ] `AssignmentsController` — my/team/all + role-scoped tests
- [ ] `MaintenanceController` + tests
- [ ] `IssuesController` + tests
- [ ] `VendorsController` + tests
- [ ] `CategoriesController` + tests
- [ ] `EmployeesController` + tests
- [ ] `DashboardController` + tests
- [ ] `ReportsController` + tests

### Program.cs

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => {
        options.TokenValidationParameters = new TokenValidationParameters {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options => {
    options.AddPolicy("AdminOnly",       p => p.RequireRole("Admin"));
    options.AddPolicy("AdminOrManager",  p => p.RequireRole("Admin", "Manager"));
});

builder.Services.AddCors(options =>
    options.AddPolicy("AllowAngular",
        p => p.WithOrigins("http://localhost:4200", "https://assetflow.azurestaticapps.net")
              .AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddSwaggerGen(c => {
    // JWT support in Swagger UI
});

builder.Services.AddControllers();

var app = builder.Build();
app.UseMiddleware<ExceptionMiddleware>();
app.UseCors("AllowAngular");
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.MapControllers();
app.Run();

public partial class Program { } // Required for WebApplicationFactory
```

The `public partial class Program` line is required so `WebApplicationFactory<Program>` can reference it from the test project.

### Exception Middleware

```csharp
// src/AssetFlow.API/Middleware/ExceptionMiddleware.cs
public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (ValidationException ex)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new {
                errors = ex.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }) });
        }
        catch (DomainException ex)
        {
            context.Response.StatusCode = 422;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            context.Response.StatusCode = 404;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            context.Response.StatusCode = 403;
            await context.Response.WriteAsJsonAsync(new { error = "Access denied." });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception");
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new { error = "An unexpected error occurred." });
        }
    }
}
```

---

### Week 3 Wrap-Up Checklist

- [ ] `dotnet test` green — 45+ tests across domain, application, infrastructure, and API layers
- [ ] Every controller action has at least one integration test
- [ ] Role-based tests verify Admin-only endpoints return 403 for Employee and Auditor
- [ ] The assign→return cycle integration test passes end-to-end
- [ ] `public partial class Program` exists so `WebApplicationFactory` can reference it
- [ ] Swagger UI accessible and documents all endpoints with JWT support
- [ ] Feature branch merged to `develop` via PR

---

## Common TDD Gotchas This Week

**`IClassFixture` shares the factory across tests in a class.** The in-memory database is shared. Use deterministic fixed GUIDs in `IntegrationTestSeedData` so tests can reference known records without querying first.

**`EnsureCreated` vs `Migrate` in tests.** Use `EnsureCreated` for integration tests — it creates the schema from the model directly without running migration SQL, which is faster and avoids migration-ordering issues.

**`public partial class Program`.** Without this line, the test project cannot reference `Program` as the generic argument to `WebApplicationFactory<Program>` and the project will fail to compile.

**In-memory DB does not enforce FK constraints.** If you need FK constraint tests, use a real SQL Server instance (Testcontainers is ideal). For most tests, in-memory is sufficient.
