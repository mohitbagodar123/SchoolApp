using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using School.Identity.Api;
using School.Identity.Infrastructure;
using School.SharedKernel;
using School.Tenancy.Api;
using School.Tenancy.Infrastructure;
using School.Records.Api;
using School.Records.Infrastructure;
using School.Attendance.Api;
using School.Attendance.Infrastructure;
using School.Academics.Api;
using School.Academics.Infrastructure;
using School.Messaging.Api;
using School.Messaging.Infrastructure;
using School.Audit.Api;
using School.Audit.Infrastructure;
using School.Dashboard.Api;
using School.Dashboard.Infrastructure;
using School.Fees.Api;
using School.Fees.Infrastructure;
using School.Host.Api;
using School.Host.Api.Middleware;
using School.Host.Api.Security;

var builder = WebApplication.CreateBuilder(args);

// Register SharedKernel (CQRS dispatchers, multi-tenancy, outbox)
builder.Services.AddSharedKernel(builder.Configuration);

// Register Identity Module
builder.Services.AddIdentityModule(builder.Configuration);

// Register Tenancy Module
builder.Services.AddTenancyModule(builder.Configuration);

// Register Records Module
builder.Services.AddRecordsModule(builder.Configuration);

// Register Attendance Module
builder.Services.AddAttendanceModule(builder.Configuration);

// Register Academics Module
builder.Services.AddAcademicsModule(builder.Configuration);

// Register Messaging Module
builder.Services.AddMessagingModule(builder.Configuration);

// Register Audit Module
builder.Services.AddAuditModule(builder.Configuration);

// Register Dashboard Module
builder.Services.AddDashboardModule(builder.Configuration);

// Register Fees Module
builder.Services.AddFeesModule(builder.Configuration);

// Add Authentication & JWT Bearer
var jwtSecret = builder.Configuration["Jwt:SigningKey"] ?? "default_development_secret_signing_key_at_least_32_chars_2026";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "https://vidyalaya.local";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "https://vidyalaya.local";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionAuthorizationPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

// OpenAPI, CORS & ProblemDetails
var allowedCorsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("AppCors", policy =>
    {
        if (builder.Environment.IsDevelopment() && allowedCorsOrigins.Length == 0)
        {
            policy.SetIsOriginAllowed(origin =>
                    Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                    (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                     uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)))
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
        else if (allowedCorsOrigins.Length > 0)
        {
            policy.WithOrigins(allowedCorsOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
    });
});
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.MapOpenApi();
    app.MapDevEndpoints();
}
else
{
    app.UseExceptionHandler();
}

app.UseCors("AppCors");
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

// Root & Health
app.MapGet("/", () => Results.Ok(new { Name = "Vidyalaya School Management API", Version = "1.0.0" }));

app.MapGet("/api/v1/health", () => Results.Ok(new
{
    status = "Healthy",
    timestamp = DateTimeOffset.UtcNow
}))
.WithName("getHealth")
.WithTags("Health");

// Map Identity Module Endpoints
app.MapIdentityEndpoints();

// Map Tenancy Module Endpoints
app.MapTenancyEndpoints();

// Map Records Module Endpoints
app.MapRecordsEndpoints();

// Map Attendance Module Endpoints
app.MapAttendanceEndpoints();

// Map Academics Module Endpoints
app.MapAcademicsEndpoints();

// Map Messaging Module Endpoints
app.MapMessagingEndpoints();

// Map Audit Module Endpoints
app.MapAuditEndpoints();

// Map Dashboard Module Endpoints
app.MapDashboardEndpoints();

// Map Fees Module Endpoints
app.MapFeesEndpoints();

app.Run();

// For test fixture visibility
public partial class Program { }
