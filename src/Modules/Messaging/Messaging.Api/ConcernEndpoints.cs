using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using School.Messaging.Application.Commands;
using School.Messaging.Application.Queries;
using School.Messaging.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Messaging.Api;

public static class ConcernEndpoints
{
    public static IEndpointRouteBuilder MapConcernEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapGroup("/api/v1/concerns")
            .WithTags("Concerns")
            .RequireAuthorization();

        group.MapPost("/", async (
            CreateConcernRequestDto request,
            ICommandHandler<CreateConcernCommand, ConcernDetailDto> handler,
            CancellationToken ct) =>
        {
            var command = new CreateConcernCommand(
                request.RecipientType,
                request.Category,
                request.Priority,
                request.Subject,
                request.Description,
                request.StudentId,
                request.SectionId,
                request.IsAnonymous,
                request.CallbackRequested,
                request.CallbackMode,
                request.PreferredCallbackSlot,
                request.AttachmentUrls,
                request.OperationId);

            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/concerns/{result.Value.Id}", result.Value)
                : MapError(result.Error);
        })
        .RequireAuthorization("perm:concerns.submit")
        .WithName("CreateConcern");

        group.MapGet("/mine", async (
            string? status,
            IQueryHandler<GetMyConcernsQuery, List<ConcernSummaryDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetMyConcernsQuery(status), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        })
        .RequireAuthorization("perm:concerns.read.own")
        .WithName("GetMyConcerns");

        group.MapGet("/", async (
            string? status,
            string? category,
            bool? escalatedOnly,
            bool? callbackRequestedOnly,
            IQueryHandler<GetAssignedConcernsQuery, List<ConcernSummaryDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(
                new GetAssignedConcernsQuery(status, category, escalatedOnly ?? false, callbackRequestedOnly ?? false),
                ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        })
        .RequireAuthorization("perm:concerns.manage")
        .WithName("GetAssignedConcerns");

        group.MapGet("/{id:guid}", async (
            Guid id,
            IQueryHandler<GetConcernDetailQuery, ConcernDetailDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetConcernDetailQuery(id), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        })
        .WithName("GetConcernDetail");

        group.MapPost("/{id:guid}/messages", async (
            Guid id,
            AddConcernMessageRequestDto request,
            ICommandHandler<AddConcernMessageCommand, ConcernMessageDto> handler,
            CancellationToken ct) =>
        {
            var command = new AddConcernMessageCommand(
                id,
                request.Body,
                request.AttachmentUrls,
                request.IsInternalNote,
                request.OperationId);

            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/concerns/{id}/messages/{result.Value.Id}", result.Value)
                : MapError(result.Error);
        })
        .WithName("AddConcernMessage");

        group.MapPost("/{id:guid}/escalate", async (
            Guid id,
            EscalateConcernRequestDto request,
            ICommandHandler<EscalateConcernCommand, ConcernDetailDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new EscalateConcernCommand(id, request.Reason), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        })
        .WithName("EscalateConcern");

        group.MapPatch("/{id:guid}/status", async (
            Guid id,
            UpdateConcernStatusRequestDto request,
            ICommandHandler<UpdateConcernStatusCommand, ConcernDetailDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new UpdateConcernStatusCommand(id, request.Status, request.Note), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        })
        .WithName("UpdateConcernStatus");

        group.MapPost("/{id:guid}/callback", async (
            Guid id,
            ScheduleCallbackRequestDto request,
            ICommandHandler<ScheduleCallbackCommand, ConcernDetailDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(
                new ScheduleCallbackCommand(id, request.ScheduledAt, request.CallbackMode, request.Notes),
                ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        })
        .RequireAuthorization("perm:concerns.manage")
        .WithName("ScheduleConcernCallback");

        group.MapPost("/attachments", async (
            IFormFile file,
            ITenantContext tenantContext,
            IConfiguration configuration,
            CancellationToken ct) =>
        {
            var tenantId = tenantContext.TenantId;
            if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
            {
                return Results.Problem("Tenant context missing.", statusCode: StatusCodes.Status400BadRequest);
            }

            if (file is null || file.Length == 0)
            {
                return Results.Problem("File is empty.", statusCode: StatusCodes.Status400BadRequest);
            }

            if (file.Length > 10 * 1024 * 1024)
            {
                return Results.Problem("File exceeds 10 MB limit.", statusCode: StatusCodes.Status400BadRequest);
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowedExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".png", ".jpg", ".jpeg" };
            if (!allowedExts.Contains(ext))
            {
                return Results.Problem("Unsupported file type. Allowed: PDF, PNG, JPG.", statusCode: StatusCodes.Status400BadRequest);
            }

            await using var uploadStream = file.OpenReadStream();
            var header = new byte[8];
            var readLen = await uploadStream.ReadAsync(header.AsMemory(0, 8), ct).ConfigureAwait(false);
            if (!HasValidFileSignature(ext, header.AsSpan(0, readLen)))
            {
                return Results.Problem("Uploaded file content does not match its declared extension.", statusCode: StatusCodes.Status400BadRequest);
            }

            if (uploadStream.CanSeek)
            {
                uploadStream.Position = 0;
            }

            var uploadsRoot = configuration["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
            var folder = Path.Combine(uploadsRoot, "concerns", tenantId.Value.ToString("N"));
            Directory.CreateDirectory(folder);
            var storedName = $"{Guid.CreateVersion7():N}{ext}";
            var fullPath = Path.Combine(folder, storedName);

            await using var outStream = File.Create(fullPath);
            await uploadStream.CopyToAsync(outStream, ct).ConfigureAwait(false);

            var url = $"/api/v1/concerns/attachments/{tenantId.Value}/{storedName}";
            return Results.Ok(new { url, fileName = Path.GetFileName(file.FileName), size = file.Length });
        })
        .DisableAntiforgery()
        .WithName("UploadConcernAttachment");

        group.MapGet("/attachments/{tenantId:guid}/{fileName}", (
            Guid tenantId,
            string fileName,
            ITenantContext tenantContext,
            IConfiguration configuration) =>
        {
            if (!tenantContext.TenantId.HasValue || tenantContext.TenantId.Value != tenantId)
            {
                return Results.Forbid();
            }

            var safeName = Path.GetFileName(fileName);
            var uploadsRoot = configuration["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
            var baseFolder = Path.GetFullPath(Path.Combine(uploadsRoot, "concerns", tenantId.ToString("N")));
            if (!baseFolder.EndsWith(Path.DirectorySeparatorChar))
            {
                baseFolder += Path.DirectorySeparatorChar;
            }

            var fullPath = Path.GetFullPath(Path.Combine(baseFolder, safeName));
            if (!fullPath.StartsWith(baseFolder, StringComparison.OrdinalIgnoreCase))
            {
                return Results.Forbid();
            }

            if (!File.Exists(fullPath))
            {
                return Results.NotFound();
            }

            var contentType = Path.GetExtension(safeName).ToLowerInvariant() switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                _ => "application/octet-stream"
            };
            return Results.File(fullPath, contentType, safeName);
        })
        .WithName("DownloadConcernAttachment");

        return endpoints;
    }

    private static IResult MapError(Error error) => error.Type switch
    {
        ErrorType.NotFound => Results.NotFound(new { error = error.Code, message = error.Description }),
        ErrorType.Forbidden => Results.Json(new { error = error.Code, message = error.Description }, statusCode: StatusCodes.Status403Forbidden),
        ErrorType.Unauthorized => Results.Unauthorized(),
        ErrorType.Conflict => Results.Conflict(new { error = error.Code, message = error.Description }),
        _ => Results.BadRequest(new { error = error.Code, message = error.Description })
    };

    private static bool HasValidFileSignature(string ext, ReadOnlySpan<byte> header)
    {
        return ext switch
        {
            ".pdf" => header.Length >= 4 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
            ".png" => header.Length >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            _ => false
        };
    }
}
