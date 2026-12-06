using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Identity.Application.Commands;
using School.Identity.Application.Queries;
using School.Identity.Contracts;
using School.Identity.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Identity.Api;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var authGroup = endpoints.MapGroup("/api/v1/auth").WithTags("Authentication");

        // Parent Login (Mobile + PIN)
        authGroup.MapPost("/parent/login", async (ParentLoginRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new ParentLoginCommand(req.Mobile, req.Pin, req.DeviceName, req.Platform);
            var result = await dispatcher.SendAsync(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorToProblem(result.Error);
        })
        .WithName("ParentLogin")
        .Produces<TokenResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status409Conflict);

        // 3. Staff Login
        authGroup.MapPost("/staff/login", async (StaffLoginRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new StaffLoginCommand(req.Email, req.Password, req.DeviceName, req.Platform);
            var result = await dispatcher.SendAsync(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorToProblem(result.Error);
        })
        .WithName("StaffLogin")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status409Conflict);

        // 3b. SuperAdmin Master PIN MFA Verification
        authGroup.MapPost("/mfa/verify", async (VerifyMfaRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new VerifySuperAdminMfaCommand(req.MfaChallengeToken, req.MasterPin, req.DeviceName, req.Platform);
            var result = await dispatcher.SendAsync(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorToProblem(result.Error);
        })
        .WithName("VerifySuperAdminMfa")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status409Conflict);

        // 3c. Change Password (for forced first-login rotation or self-service)
        authGroup.MapPost("/change-password", async (ChangePasswordRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new ChangePasswordCommand(req.CurrentPassword, req.NewPassword);
            var result = await dispatcher.SendAsync(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Results.Ok(new { changed = true })
                : MapErrorToProblem(result.Error);
        })
        .RequireAuthorization()
        .WithName("ChangePassword")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        // 3d. Change PIN (for parent first-login rotation or self-service)
        authGroup.MapPost("/change-pin", async (ChangePinRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new ChangePinCommand(req.CurrentPin, req.NewPin);
            var result = await dispatcher.SendAsync(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Results.Ok(new { changed = true })
                : MapErrorToProblem(result.Error);
        })
        .RequireAuthorization()
        .WithName("ChangePin")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        // 4. Refresh Token
        authGroup.MapPost("/refresh", async (RefreshTokenRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new RefreshTokenCommand(req.RefreshToken);
            var result = await dispatcher.SendAsync(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorToProblem(result.Error);
        })
        .WithName("RefreshToken")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        // 5. Switch School
        authGroup.MapPost("/switch-school", async (SwitchSchoolRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new SwitchSchoolCommand(req.TargetTenantId);
            var result = await dispatcher.SendAsync(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapErrorToProblem(result.Error);
        })
        .RequireAuthorization()
        .WithName("SwitchSchool")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        // Profile & Devices
        var meGroup = endpoints.MapGroup("/api/v1/me").WithTags("Current User").RequireAuthorization();

        meGroup.MapGet("/", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetMeQuery(), ct).ConfigureAwait(false);
            return result.IsSuccess ? Results.Ok(result.Value) : MapErrorToProblem(result.Error);
        })
        .WithName("GetMe");

        meGroup.MapGet("/memberships", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetMembershipsQuery(), ct).ConfigureAwait(false);
            return result.IsSuccess ? Results.Ok(result.Value) : MapErrorToProblem(result.Error);
        })
        .WithName("GetMemberships");

        var devicesGroup = endpoints.MapGroup("/api/v1/devices").WithTags("Device Sessions").RequireAuthorization();

        devicesGroup.MapGet("/", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetDevicesQuery(), ct).ConfigureAwait(false);
            return result.IsSuccess ? Results.Ok(result.Value) : MapErrorToProblem(result.Error);
        })
        .WithName("GetDevices");

        devicesGroup.MapDelete("/{sessionId:guid}", async (Guid sessionId, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new RevokeDeviceCommand(sessionId), ct).ConfigureAwait(false);
            return result.IsSuccess ? Results.NoContent() : MapErrorToProblem(result.Error);
        })
        .WithName("RevokeDevice");

        devicesGroup.MapPost("/register", async (
            RegisterDeviceTokenRequest req,
            ICurrentUser currentUser,
            ITenantContext tenantContext,
            IDeviceTokenRegistry registry,
            CancellationToken ct) =>
        {
            if (currentUser.UserId is null || tenantContext.TenantId is null)
            {
                return Results.Unauthorized();
            }
            if (string.IsNullOrWhiteSpace(req.Token) || string.IsNullOrWhiteSpace(req.Platform))
            {
                return Results.BadRequest(new { error = "INVALID_DEVICE_TOKEN", message = "Token and platform are required." });
            }

            await registry.RegisterDeviceTokenAsync(
                tenantContext.TenantId.Value,
                currentUser.UserId.Value,
                req.Token,
                req.Platform,
                ct).ConfigureAwait(false);

            return Results.Ok(new { registered = true });
        })
        .WithName("RegisterDeviceToken");

        devicesGroup.MapPost("/unregister", async (
            UnregisterDeviceTokenRequest req,
            ITenantContext tenantContext,
            IDeviceTokenRegistry registry,
            CancellationToken ct) =>
        {
            if (tenantContext.TenantId is null)
            {
                return Results.Unauthorized();
            }
            if (!string.IsNullOrWhiteSpace(req.Token))
            {
                await registry.InvalidateDeviceTokenAsync(tenantContext.TenantId.Value, req.Token, ct).ConfigureAwait(false);
            }
            return Results.Ok(new { unregistered = true });
        })
        .WithName("UnregisterDeviceToken");

        return endpoints;
    }

    private static IResult MapErrorToProblem(Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => error.Code == "RATE_LIMITED" ? StatusCodes.Status429TooManyRequests : StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        };

        return Results.Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Description,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}

public record ParentLoginRequest(string Mobile, string Pin, string DeviceName, string Platform);
public record StaffLoginRequest(string Email, string Password, string DeviceName, string Platform);
public record VerifyMfaRequest(string MfaChallengeToken, string MasterPin, string? DeviceName = null, string? Platform = null);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record ChangePinRequest(string CurrentPin, string NewPin);
public record RefreshTokenRequest(string RefreshToken);
public record SwitchSchoolRequest(Guid TargetTenantId);
public record RegisterDeviceTokenRequest(string Token, string Platform, string? DeviceName = null);
public record UnregisterDeviceTokenRequest(string Token);
