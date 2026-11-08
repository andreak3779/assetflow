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

// P3.7 / Issue 2 — CORS for the Angular dev server.
//
// The browser blocks cross-origin XHR/fetch before the request leaves the
// page, so the API must explicitly opt the UI's origin in. Without this,
// every call from http://localhost:4200 fails with a CORS error even
// though the endpoint itself is healthy.
//
// Origins come from configuration ("Cors:AllowedOrigins") so the dev
// origin isn't hardcoded in the pipeline. Default: the Angular dev
// server. Production overrides via Cors__AllowedOrigins__0.
const string CorsPolicyName = "AssetFlowUi";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:4200" };

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            // The bearer token travels in the Authorization header, which
            // is a "simple" header — no preflight needed for it. But
            // AllowCredentials is here because the UI may later send
            // cookies; a wildcard origin is incompatible with credentials,
            // which is exactly why we enumerate origins explicitly above.
            .AllowCredentials();
    });
});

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

// P3.7 / Issue 3 — Seed the Identity users (and their roles) so a local
// instance is actually usable: without this there are no credentials for
// POST /api/auth/login, and no ApplicationUser → Employee link, so every
// role-scoped endpoint resolves scope "unknown".
//
// Registered AFTER SeedDataHostedService so the domain Employee rows
// already exist when this runs — the seed links each user to its
// Employee by employee number. Development/Testing only.
builder.Services.AddHostedService<SeedUsersHostedService>();

var app = builder.Build();

// --- Pipeline ----------------------------------------------------------

// ExceptionMiddleware is first so every downstream error becomes a
// well-shaped ProblemDetails response. See the doc-comment on
// ExceptionMiddleware for the status-code mapping.
app.UseExceptionMiddleware();

// P1.3: auth pipeline. Authentication must run before authorization so
// [Authorize] attributes can read the principal populated by the JWT
// bearer middleware.
//
// P3.7 — CORS ordering matters here. The CORS middleware must run BEFORE
// UseAuthentication/UseAuthorization, because a browser preflight
// (OPTIONS) request deliberately carries no credentials — if
// authorization ran first, the [Authorize] filter would reject the
// preflight with 401 and the real request would never be sent.
//
// UseRouting is added implicitly by WebApplication around this
// pipeline, so endpoint metadata (and therefore the CORS policy) is
// already resolved by the time UseCors runs.
app.UseCors(CorsPolicyName);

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
