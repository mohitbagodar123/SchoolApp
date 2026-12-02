using School.Messaging.Domain.Enums;

namespace School.Messaging.Application.Common;

public record RecipientTarget(
    Guid RecipientId,
    string RecipientType,
    string? DeviceToken,
    string? MobileNumber,
    string PreferredLanguage,
    IReadOnlyList<string>? DeviceTokens = null);

public interface IAudienceResolver
{
    Task<List<RecipientTarget>> ResolveAudienceAsync(
        Guid tenantId,
        AudienceType audienceType,
        Guid? targetId,
        List<Guid>? specificRecipientIds,
        CancellationToken cancellationToken = default)
        => ResolveAudienceAsync(tenantId, audienceType, targetId, specificRecipientIds, null, cancellationToken);

    Task<List<RecipientTarget>> ResolveAudienceAsync(
        Guid tenantId,
        AudienceType audienceType,
        Guid? targetId,
        List<Guid>? specificRecipientIds,
        string? targetRole,
        CancellationToken cancellationToken = default);
}
