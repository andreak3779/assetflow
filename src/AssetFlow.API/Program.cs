using AssetFlow.Application;
using AssetFlow.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddInfrastructureServices(
    builder.Configuration.GetConnectionString("AssetFlowDb")
    ?? throw new InvalidOperationException("ConnectionStrings:AssetFlowDb is not configured."));
builder.Services.AddApplicationServices();

var app = builder.Build();

// Ensure the schema exists on first run (idempotent).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AssetFlow.Infrastructure.Data.AssetFlowDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Run();
