using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Audit.Application.Queries;
using School.Audit.Contracts.DTOs;
using School.SharedKernel.CQRS;

namespace School.Audit.Api;

public static class AuditEndpoints
{
    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapGroup("/api/v1/audit-logs")
            .WithTags("Audit")
            .RequireAuthorization("perm:audit.read");

        group.MapGet("/", async (
            Guid? actorUserId,
            string? entityName,
            string? action,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? page,
            int? pageSize,
            IQueryHandler<GetAuditLogsQuery, List<AuditLogDto>> handler,
            CancellationToken ct) =>
        {
            var filter = new AuditLogFilterDto(
                actorUserId,
                entityName,
                action,
                from,
                to,
                page ?? 1,
                pageSize ?? 50);

            var result = await handler.HandleAsync(new GetAuditLogsQuery(filter), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Description });
        })
        .WithName("GetAuditLogs");

        return endpoints;
    }
}
