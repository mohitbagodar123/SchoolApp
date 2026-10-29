using School.Identity.Contracts;
using School.Messaging.Application.Common;
using School.Messaging.Domain.Enums;
using School.Records.Contracts;

namespace School.Messaging.Infrastructure.Services;

public class AudienceResolver : IAudienceResolver
{
    private readonly IStudentDirectory _studentDirectory;
    private readonly IGuardianLinks _guardianLinks;
    private readonly IDeviceTokenRegistry _deviceTokenRegistry;

    public AudienceResolver(
        IStudentDirectory studentDirectory,
        IGuardianLinks guardianLinks,
        IDeviceTokenRegistry deviceTokenRegistry)
    {
        _studentDirectory = studentDirectory;
        _guardianLinks = guardianLinks;
        _deviceTokenRegistry = deviceTokenRegistry;
    }

    public async Task<List<RecipientTarget>> ResolveAudienceAsync(
        Guid tenantId,
        AudienceType audienceType,
        Guid? targetId,
        List<Guid>? specificRecipientIds,
        CancellationToken cancellationToken = default)
    {
        var targets = new List<RecipientTarget>();

        if (audienceType == AudienceType.Section && targetId.HasValue)
        {
            var students = await _studentDirectory.GetStudentsBySectionAsync(tenantId, targetId.Value, cancellationToken);
            foreach (var student in students)
            {
                var guardians = await _guardianLinks.GetGuardiansForStudentAsync(tenantId, student.Id, cancellationToken);
                foreach (var g in guardians)
                {
                    var token = await _deviceTokenRegistry.GetActiveDeviceTokenAsync(tenantId, g.GuardianId, cancellationToken);
                    targets.Add(new RecipientTarget(g.GuardianId, "Guardian", token, g.Mobile, "en"));
                }
            }
        }
        else if (audienceType == AudienceType.Student && targetId.HasValue)
        {
            var guardians = await _guardianLinks.GetGuardiansForStudentAsync(tenantId, targetId.Value, cancellationToken);
            foreach (var g in guardians)
            {
                var token = await _deviceTokenRegistry.GetActiveDeviceTokenAsync(tenantId, g.GuardianId, cancellationToken);
                targets.Add(new RecipientTarget(g.GuardianId, "Guardian", token, g.Mobile, "en"));
            }
        }
        else if (specificRecipientIds != null && specificRecipientIds.Count > 0)
        {
            foreach (var id in specificRecipientIds)
            {
                var token = await _deviceTokenRegistry.GetActiveDeviceTokenAsync(tenantId, id, cancellationToken);
                targets.Add(new RecipientTarget(id, "Individual", token, null, "en"));
            }
        }

        // Deduplicate targets by RecipientId
        return targets.DistinctBy(t => t.RecipientId).ToList();
    }
}
