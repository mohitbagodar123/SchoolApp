using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using School.Identity.Api;
using School.Identity.Application.Common;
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
using School.Payroll.Api;
using School.Payroll.Infrastructure;
using School.Host.Api;
using School.Host.Api.Hubs;
using School.Host.Api.Middleware;
using School.Host.Api.Security;
using School.Host.Api.Services;
using School.Messaging.Application.Common;

var builder = WebApplication.CreateBuilder(args);

// Supply dev-only fallback secrets exclusively in Development; fail closed in non-Development
const string devJwtFallback = "default_development_secret_signing_key_at_least_32_chars_2026";
const string devOtpFallback = "vidyalaya_dev_otp_hmac_key_at_least_32_chars_2026";
const string devWebhookFallback = "vidyalaya_fee_webhook_secret_2026";
const string devSmsWebhookFallback = "vidyalaya_sms_dlr_webhook_secret_2026";
const string devEncFallback = "vidyalaya_aes_256_encryption_key_sample_2026_at_least_32";

if (builder.Environment.IsDevelopment())
{
    var devOverrides = new Dictionary<string, string?>();
    if (string.IsNullOrWhiteSpace(builder.Configuration["Jwt:SigningKey"])) devOverrides["Jwt:SigningKey"] = devJwtFallback;
    if (string.IsNullOrWhiteSpace(builder.Configuration["Otp:SecretKey"])) devOverrides["Otp:SecretKey"] = devOtpFallback;
    if (string.IsNullOrWhiteSpace(builder.Configuration["Fees:WebhookSecret"])) devOverrides["Fees:WebhookSecret"] = devWebhookFallback;
    if (string.IsNullOrWhiteSpace(builder.Configuration["Messaging:DlrWebhookSecret"])) devOverrides["Messaging:DlrWebhookSecret"] = devSmsWebhookFallback;
    if (string.IsNullOrWhiteSpace(builder.Configuration["Security:EncryptionKey"])) devOverrides["Security:EncryptionKey"] = devEncFallback;
    if (devOverrides.Count > 0)
    {
        builder.Configuration.AddInMemoryCollection(devOverrides);
    }
}
else
{
    ValidateRequiredSecret(builder.Configuration, "Jwt:SigningKey", 32, devJwtFallback);
    ValidateRequiredSecret(builder.Configuration, "Otp:SecretKey", 32, devOtpFallback);
    ValidateRequiredSecret(builder.Configuration, "Fees:WebhookSecret", 32, devWebhookFallback);
    ValidateRequiredSecret(builder.Configuration, "Messaging:DlrWebhookSecret", 32, devSmsWebhookFallback);
    ValidateRequiredSecret(builder.Configuration, "Security:EncryptionKey", 32, devEncFallback);
    if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Default")))
    {
        throw new InvalidOperationException("ConnectionStrings:Default must be configured in non-Development environments.");
    }
}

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
builder.Services.AddSignalR();
builder.Services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();

// Register Audit Module
builder.Services.AddAuditModule(builder.Configuration);

// Register Dashboard Module
builder.Services.AddDashboardModule(builder.Configuration);

// Register Fees Module
builder.Services.AddFeesModule(builder.Configuration);

// Register Payroll Module
builder.Services.AddPayrollModule(builder.Configuration);

// Add Authentication & JWT Bearer
var jwtSecret = builder.Configuration["Jwt:SigningKey"]!;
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
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/hubs/notifications", StringComparison.OrdinalIgnoreCase))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var subClaim = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                               ?? context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var devClaim = context.Principal?.FindFirst("dev")?.Value;
                var verClaim = context.Principal?.FindFirst("ver")?.Value;

                if (!Guid.TryParse(subClaim, out var userId) ||
                    !Guid.TryParse(devClaim, out var deviceId) ||
                    !int.TryParse(verClaim, out var tokenVer))
                {
                    context.Fail("Missing required session claims.");
                    return;
                }

                var identityDb = context.HttpContext.RequestServices.GetService<IIdentityDbContext>();
                if (identityDb is null)
                {
                    return;
                }

                var now = DateTimeOffset.UtcNow;
                var session = await identityDb.DeviceSessions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == deviceId && s.UserId == userId, context.HttpContext.RequestAborted)
                    .ConfigureAwait(false);

                if (session is null || session.IsRevoked || session.IsExpired(now))
                {
                    context.Fail("Device session is revoked or expired.");
                    return;
                }

                var user = await identityDb.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == userId, context.HttpContext.RequestAborted)
                    .ConfigureAwait(false);

                if (user is null || user.IsLockedOut(now) || user.PermissionVersion != tokenVer)
                {
                    context.Fail("User session is no longer valid.");
                }
            }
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
                     uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                     uri.Host.EndsWith(".trycloudflare.com", StringComparison.OrdinalIgnoreCase)))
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
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("127.0.0.0/8"));
    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("10.0.0.0/8"));
    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("172.16.0.0/12"));
    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("192.168.0.0/16"));
    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("::1/128"));
});
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var isAuth = httpContext.Request.Path.StartsWithSegments("/api/v1/auth", StringComparison.OrdinalIgnoreCase);
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"{clientIp}:{(isAuth ? "auth" : "api")}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = isAuth ? 20 : 180,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapDevEndpoints();
    var uploadsRoot = builder.Configuration["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
    School.Host.Api.Seeding.DemoAvatarGenerator.EnsureDemoAvatars(uploadsRoot);
}

app.UseCors("AppCors");
app.UseRateLimiter();
app.UseMiddleware<PlatformIpAllowlistMiddleware>();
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

// Map Payroll Module Endpoints
app.MapPayrollEndpoints();

// Map SignalR Notification Hub
app.MapHub<NotificationHub>("/hubs/notifications");

if (!string.IsNullOrWhiteSpace(app.Configuration["SuperAdmin:Email"]))
{
    try
    {
        await School.Host.Api.Seeding.DatabaseInitializer.SeedSuperAdminFromConfigAsync(app.Services, app.Configuration);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Skipped SuperAdmin startup seed (database may not be initialized yet).");
    }
}

app.Run();

static void ValidateRequiredSecret(IConfiguration configuration, string key, int minLength, string forbiddenDefault)
{
    var value = configuration[key];
    if (string.IsNullOrWhiteSpace(value) ||
        value.Length < minLength ||
        string.Equals(value, forbiddenDefault, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"{key} must be explicitly configured with at least {minLength} characters in non-Development environments.");
    }
}

// For test fixture visibility
public partial class Program { }
