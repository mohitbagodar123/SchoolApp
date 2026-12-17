using System.Text.Json;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.SharedKernel.MultiTenancy;

namespace School.Identity.Application.Commands;

internal static class LoginAuditHelper
{
    public static async Task TryWriteLoginEventAsync(
        IAuditWriter? auditWriter,
        ISystemScope? systemScope,
        Guid tenantId,
        Guid? actorUserId,
        string actorRole,
        string action,
        string entityName,
        string entityId,
        string platform,
        string deviceName,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        if (auditWriter is null)
        {
            return;
        }

        var metadata = reason is null
            ? JsonSerializer.Serialize(new { platform, deviceName })
            : JsonSerializer.Serialize(new { platform, deviceName, reason });

        using var scope = systemScope?.Begin($"Record {action} audit entry");
        await auditWriter.WriteAsync(
            new CreateAuditEntryDto(
                tenantId,
                actorUserId,
                actorRole,
                action,
                entityName,
                entityId,
                AfterStateJson: metadata),
            cancellationToken).ConfigureAwait(false);
    }
}
