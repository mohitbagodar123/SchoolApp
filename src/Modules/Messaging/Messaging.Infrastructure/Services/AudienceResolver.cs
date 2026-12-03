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
    private readonly IUserDirectory? _userDirectory;

    public AudienceResolver(
        IStudentDirectory studentDirectory,
        IGuardianLinks guardianLinks,
        IDeviceTokenRegistry deviceTokenRegistry,
        IUserDirectory? userDirectory = null)
    {
        _studentDirectory = studentDirectory;
        _guardianLinks = guardianLinks;
        _deviceTokenRegistry = deviceTokenRegistry;
        _userDirectory = userDirectory;
    }

    public async Task<List<RecipientTarget>> ResolveAudienceAsync(
        Guid tenantId,
        AudienceType audienceType,
        Guid? targetId,
        List<Guid>? specificRecipientIds,
        string? targetRole,
        CancellationToken cancellationToken = default)
    {
        var targets = new List<RecipientTarget>();

        if (audienceType == AudienceType.Section && targetId.HasValue)
        {
            var students = await _studentDirectory.GetStudentsBySectionAsync(tenantId, targetId.Value, cancellationToken);
            await AddGuardiansForStudentsAsync(tenantId, students.Select(s => s.Id), targets, cancellationToken);
        }
        else if (audienceType == AudienceType.ClassRoom && targetId.HasValue)
        {
            var students = await _studentDirectory.GetStudentsByClassAsync(tenantId, targetId.Value, cancellationToken);
            await AddGuardiansForStudentsAsync(tenantId, students.Select(s => s.Id), targets, cancellationToken);
        }
        else if (audienceType == AudienceType.Student && targetId.HasValue)
        {
            await AddGuardiansForStudentsAsync(tenantId, [targetId.Value], targets, cancellationToken);
        }
        else if (audienceType == AudienceType.Role && _userDirectory != null && !string.IsNullOrWhiteSpace(targetRole))
        {
            var userIds = await _userDirectory.GetUserIdsByRoleAsync(tenantId, targetRole, cancellationToken);
            foreach (var userId in userIds)
            {
                var tokens = await _deviceTokenRegistry.GetActiveDeviceTokensAsync(tenantId, userId, cancellationToken);
                var mobile = await _userDirectory.GetUserMobileAsync(userId, cancellationToken);
                targets.Add(new RecipientTarget(userId, targetRole.Trim(), tokens.Count > 0 ? tokens[0] : null, mobile, "en", tokens));
            }
        }
        else if (audienceType == AudienceType.School && _userDirectory != null)
        {
            var userIds = await _userDirectory.GetActiveUserIdsAsync(tenantId, cancellationToken);
            foreach (var userId in userIds)
            {
                var tokens = await _deviceTokenRegistry.GetActiveDeviceTokensAsync(tenantId, userId, cancellationToken);
                var mobile = await _userDirectory.GetUserMobileAsync(userId, cancellationToken);
                targets.Add(new RecipientTarget(userId, "SchoolMember", tokens.Count > 0 ? tokens[0] : null, mobile, "en", tokens));
            }
        }
        else if (specificRecipientIds != null && specificRecipientIds.Count > 0)
        {
            foreach (var id in specificRecipientIds)
            {
                var tokens = await _deviceTokenRegistry.GetActiveDeviceTokensAsync(tenantId, id, cancellationToken);
                var mobile = _userDirectory != null
                    ? await _userDirectory.GetUserMobileAsync(id, cancellationToken)
                    : null;
                targets.Add(new RecipientTarget(id, "Individual", tokens.Count > 0 ? tokens[0] : null, mobile, "en", tokens));
            }
        }

        // Deduplicate targets by RecipientId
        return targets.DistinctBy(t => t.RecipientId).ToList();
    }

    private async Task AddGuardiansForStudentsAsync(
        Guid tenantId,
        IEnumerable<Guid> studentIds,
        List<RecipientTarget> targets,
        CancellationToken cancellationToken)
    {
        foreach (var studentId in studentIds)
        {
            var guardians = await _guardianLinks.GetGuardiansForStudentAsync(tenantId, studentId, cancellationToken);
            foreach (var g in guardians)
            {
                var recipientId = g.GuardianId;
                if (_userDirectory != null && !string.IsNullOrWhiteSpace(g.Mobile))
                {
                    var userId = await _userDirectory.GetUserIdByMobileAsync(tenantId, g.Mobile, cancellationToken);
                    if (userId.HasValue)
                    {
                        recipientId = userId.Value;
                    }
                }
                var tokens = await _deviceTokenRegistry.GetActiveDeviceTokensAsync(tenantId, recipientId, cancellationToken);
                targets.Add(new RecipientTarget(recipientId, "Guardian", tokens.Count > 0 ? tokens[0] : null, g.Mobile, "en", tokens));
            }
        }
    }
}
