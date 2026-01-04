using SALT.Persistence;
using SALT.TaxEngine;
using SALT.Optimization.Orchestrator;

var builder = WebApplication.CreateBuilder(args);

// Add Aspire service defaults (telemetry, health checks, service discovery)
builder.AddServiceDefaults();

// Add database context with Aspire SQL Server integration
builder.AddSaltDatabase();

// Add tax engine services
var stateRulesPath = Path.Combine(
    builder.Environment.ContentRootPath,
    "..", "..", "Tax", "SALT.Jurisdictions.States");
builder.Services.AddTaxEngine(stateRulesPath);

// Add optimization services (compiler, quantum solver, orchestrator)
builder.Services.AddOptimizationServices();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SALT Tax Optimization API", Version = "v1" });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.MapDefaultEndpoints(); // Aspire health checks

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Temporary test endpoint
app.MapGet("/", () => new
{
    Service = "SALT Tax Optimization API",
    Version = "1.0.0",
    Status = "Running"
})
.WithName("Root")
.WithOpenApi();

// Initialize database on startup
await app.Services.InitializeDatabaseAsync();

app.Run();
