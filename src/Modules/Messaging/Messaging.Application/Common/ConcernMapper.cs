using School.Messaging.Contracts.DTOs;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;

namespace School.Messaging.Application.Common;

internal static class ConcernMapper
{
    public static ConcernSummaryDto ToSummaryDto(
        Concern concern,
        bool viewerIsParent,
        string? studentName,
        string? parentDisplayName,
        DateTimeOffset now)
    {
        var canParentEscalate = viewerIsParent
            && concern.RecipientType != ConcernRecipientType.Principal
            && concern.Status is ConcernStatus.Open or ConcernStatus.InProgress
            && concern.CreatedAt <= now.AddHours(-24);

        var preview = concern.Description.Length <= 140
            ? concern.Description
            : concern.Description[..137] + "...";

        var maskedParentName = concern.IsAnonymous && !viewerIsParent
            ? "Anonymous Parent"
            : (string.IsNullOrWhiteSpace(parentDisplayName) ? "Parent" : parentDisplayName);

        return new ConcernSummaryDto(
            Id: concern.Id,
            TicketNumber: concern.TicketNumber,
            RecipientType: concern.RecipientType.ToString(),
            Category: concern.Category.ToString(),
            Priority: concern.Priority.ToString(),
            Status: concern.Status.ToString(),
            Subject: concern.Subject,
            DescriptionPreview: preview,
            StudentId: concern.IsAnonymous && !viewerIsParent ? null : concern.StudentId,
            StudentName: concern.IsAnonymous && !viewerIsParent ? null : studentName,
            SectionId: concern.SectionId,
            ParentDisplayName: maskedParentName,
            IsAnonymous: concern.IsAnonymous,
            IsEscalated: concern.IsEscalated,
            CallbackRequested: concern.CallbackRequested,
            CallbackMode: concern.CallbackMode?.ToString(),
            PreferredCallbackSlot: concern.PreferredCallbackSlot,
            CallbackScheduledAt: concern.CallbackScheduledAt,
            MessageCount: concern.Messages.Count,
            CanParentEscalate: canParentEscalate,
            CreatedAt: concern.CreatedAt,
            UpdatedAt: concern.UpdatedAt);
    }

    public static ConcernDetailDto ToDetailDto(
        Concern concern,
        bool viewerIsParent,
        string? studentName,
        string? parentDisplayName,
        DateTimeOffset now)
    {
        var canParentEscalate = viewerIsParent
            && concern.RecipientType != ConcernRecipientType.Principal
            && concern.Status is ConcernStatus.Open or ConcernStatus.InProgress
            && concern.CreatedAt <= now.AddHours(-24);

        var canParentReopen = viewerIsParent
            && concern.Status == ConcernStatus.Resolved
            && (!concern.ResolvedAt.HasValue || concern.ResolvedAt.Value >= now.AddDays(-7));

        var maskedParentName = concern.IsAnonymous && !viewerIsParent
            ? "Anonymous Parent"
            : (string.IsNullOrWhiteSpace(parentDisplayName) ? "Parent" : parentDisplayName);

        var visibleMessages = concern.Messages
            .Where(m => !viewerIsParent || !m.IsInternalNote)
            .OrderBy(m => m.CreatedAt)
            .Select(m =>
            {
                var senderName = concern.IsAnonymous
                    && !viewerIsParent
                    && string.Equals(m.SenderRole, "Parent", StringComparison.OrdinalIgnoreCase)
                    ? "Anonymous Parent"
                    : m.SenderDisplayName;

                return new ConcernMessageDto(
                    Id: m.Id,
                    ConcernId: m.ConcernId,
                    SenderUserId: concern.IsAnonymous && !viewerIsParent && string.Equals(m.SenderRole, "Parent", StringComparison.OrdinalIgnoreCase)
                        ? Guid.Empty
                        : m.SenderUserId,
                    SenderRole: m.SenderRole,
                    SenderDisplayName: senderName,
                    Body: m.Body,
                    AttachmentUrls: m.AttachmentUrls,
                    IsInternalNote: m.IsInternalNote,
                    IsSystemEvent: m.IsSystemEvent,
                    CreatedAt: m.CreatedAt);
            })
            .ToList();

        return new ConcernDetailDto(
            Id: concern.Id,
            TicketNumber: concern.TicketNumber,
            RecipientType: concern.RecipientType.ToString(),
            Category: concern.Category.ToString(),
            Priority: concern.Priority.ToString(),
            Status: concern.Status.ToString(),
            Subject: concern.Subject,
            Description: concern.Description,
            StudentId: concern.IsAnonymous && !viewerIsParent ? null : concern.StudentId,
            StudentName: concern.IsAnonymous && !viewerIsParent ? null : studentName,
            SectionId: concern.SectionId,
            ParentDisplayName: maskedParentName,
            IsAnonymous: concern.IsAnonymous,
            IsEscalated: concern.IsEscalated,
            EscalatedAt: concern.EscalatedAt,
            EscalationReason: concern.EscalationReason,
            CallbackRequested: concern.CallbackRequested,
            CallbackMode: concern.CallbackMode?.ToString(),
            PreferredCallbackSlot: concern.PreferredCallbackSlot,
            CallbackScheduledAt: concern.CallbackScheduledAt,
            CallbackNotes: concern.CallbackNotes,
            AttachmentUrls: concern.AttachmentUrls,
            CanParentEscalate: canParentEscalate,
            CanParentReopen: canParentReopen,
            ResolvedAt: concern.ResolvedAt,
            ClosedAt: concern.ClosedAt,
            CreatedAt: concern.CreatedAt,
            UpdatedAt: concern.UpdatedAt,
            Messages: visibleMessages);
    }

    public static bool IsSafeAttachmentUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return url.StartsWith("/api/v1/", StringComparison.OrdinalIgnoreCase)
            || (Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp));
    }
}
