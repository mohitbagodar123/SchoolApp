using School.Messaging.Domain.Enums;

namespace School.Messaging.Application.Common;

public record RecipientTarget(
    Guid RecipientId,
    string RecipientType,
    string? DeviceToken,
    string? MobileNumber,
    string PreferredLanguage);

public interface IAudienceResolver
{
    Task<List<RecipientTarget>> ResolveAudienceAsync(
        Guid tenantId,
        AudienceType audienceType,
        Guid? targetId,
        List<Guid>? specificRecipientIds,
        CancellationToken cancellationToken = default);
}
