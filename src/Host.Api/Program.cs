using School.SharedKernel;

var builder = WebApplication.CreateBuilder(args);

// Register SharedKernel services
builder.Services.AddSharedKernel();

// Add services
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();

// Root and Health Endpoints
app.MapGet("/", () => Results.Ok(new { Name = "Vidyalaya School Management API", Version = "1.0.0" }));

app.MapGet("/api/v1/health", () => Results.Ok(new
{
    status = "Healthy",
    timestamp = DateTimeOffset.UtcNow
}))
.WithName("getHealth")
.WithTags("Health");

app.Run();

// For test fixture visibility
public partial class Program { }
