using AssetFlow.API.Middleware;
using AssetFlow.Application;
using AssetFlow.Application.Abstractions;
using AssetFlow.Infrastructure;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

// --- Services ----------------------------------------------------------

// OpenAPI generation (P0.6: native Microsoft.AspNetCore.OpenApi, not
// Swashbuckle). The spec is served at /openapi/v1.json in Development.
builder.Services.AddOpenApi();

// Cosmos-backed DbContext (domain entities). Identity tables live on a
// separate SQLite DbContext (P1.1). Both connection strings are committed
// to appsettings.json (local-only emulator default — see P0.0.9 in the
// status doc) and can be overridden via env vars
// ConnectionStrings__AssetFlowDb and ConnectionStrings__AssetFlowIdentityDb.
builder.Services.AddInfrastructureServices(
    builder.Configuration.GetConnectionString("AssetFlowDb")
    ?? throw new InvalidOperationException("ConnectionStrings:AssetFlowDb is not configured."),
    identityConnectionString: builder.Configuration.GetConnectionString("AssetFlowIdentityDb"));

// P1.3: JWT bearer middleware + IJwtService + authorization policies.
// JwtSettings is bound from the "Jwt" section in appsettings.json. The
// key is committed for local-dev only — production must override via
// env var (no production deploy in scope).
var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("Jwt configuration section is missing.");
builder.Services.AddJwtAuthentication(jwtSettings);

// MediatR + FluentValidation + the validation pipeline behaviour.
builder.Services.AddApplicationServices();

// Controllers — discovered by the framework via the [ApiController] attribute.
// Enums are serialised as their string name on the wire (e.g. "High" not 2).
// Without this, every consumer (Angular, .http, integration tests) would
// have to know the underlying integer values, and any reorder of an enum
// would silently break callers. Pass D coordinated change: the wire
// format for every enum field is now its ToString() name. The test
// client mirrors this via TestJson.ReadJsonAsync (the in-tree helper
// that adds the same converter to the deserialiser).
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter()));

// Cosmos has no relational migrations. The bootstrapper is the equivalent of
// `db.Database.Migrate()` — it EnsureCreatedAsync()s the database on startup
// and is a no-op on subsequent boots.
builder.Services.AddHostedService<CosmosBootstrapper>();

// SeedData runs after the bootstrapper (IHostedService.StartAsync order is
// registration order). It only runs in Development or Testing; production
// gets nothing. Idempotent: re-runs are a no-op.
builder.Services.AddHostedService<SeedDataHostedService>();

var app = builder.Build();

// --- Pipeline ----------------------------------------------------------

// ExceptionMiddleware is first so every downstream error becomes a
// well-shaped ProblemDetails response. See the doc-comment on
// ExceptionMiddleware for the status-code mapping.
app.UseExceptionMiddleware();

// P1.3: auth pipeline. Authentication must run before authorization so
// [Authorize] attributes can read the principal populated by the JWT
// bearer middleware.
app.UseAuthentication();
app.UseAuthorization();

// Disable HTTPS redirect in tests (the WebApplicationFactory host is HTTP).
// Production keeps UseHttpsRedirection.
if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();

// Marker for WebApplicationFactory<Program> in the integration tests.
// Without this line, the implicit Program class is internal and the
// factory cannot resolve the entry point.
public partial class Program;
