using AssetFlow.Application;
using AssetFlow.Infrastructure;
using AssetFlow.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddInfrastructureServices(
    builder.Configuration.GetConnectionString("AssetFlowDb")
    ?? throw new InvalidOperationException("ConnectionStrings:AssetFlowDb is not configured."));
builder.Services.AddApplicationServices();

// Cosmos has no relational migrations. The bootstrapper is the equivalent of
// `db.Database.Migrate()` — it EnsureCreatedAsync()s the database on startup
// and is a no-op on subsequent boots.
builder.Services.AddHostedService<CosmosBootstrapper>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Run();
