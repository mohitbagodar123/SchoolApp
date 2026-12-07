namespace School.Messaging.Contracts.DTOs;

public record CreateConcernRequestDto(
    string RecipientType,
    string Category,
    string Priority,
    string Subject,
    string Description,
    Guid? StudentId = null,
    Guid? SectionId = null,
    bool IsAnonymous = false,
    bool CallbackRequested = false,
    string? CallbackMode = null,
    string? PreferredCallbackSlot = null,
    List<string>? AttachmentUrls = null,
    Guid? OperationId = null);

public record AddConcernMessageRequestDto(
    string Body,
    List<string>? AttachmentUrls = null,
    bool IsInternalNote = false,
    Guid? OperationId = null);

public record EscalateConcernRequestDto(
    string Reason);

public record UpdateConcernStatusRequestDto(
    string Status,
    string? Note = null);

public record ScheduleCallbackRequestDto(
    DateTimeOffset ScheduledAt,
    string? CallbackMode = null,
    string? Notes = null);

public record ConcernSummaryDto(
    Guid Id,
    string TicketNumber,
    string RecipientType,
    string Category,
    string Priority,
    string Status,
    string Subject,
    string DescriptionPreview,
    Guid? StudentId,
    string? StudentName,
    Guid? SectionId,
    string ParentDisplayName,
    bool IsAnonymous,
    bool IsEscalated,
    bool CallbackRequested,
    string? CallbackMode,
    string? PreferredCallbackSlot,
    DateTimeOffset? CallbackScheduledAt,
    int MessageCount,
    bool CanParentEscalate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public record ConcernMessageDto(
    Guid Id,
    Guid ConcernId,
    Guid SenderUserId,
    string SenderRole,
    string SenderDisplayName,
    string Body,
    List<string> AttachmentUrls,
    bool IsInternalNote,
    bool IsSystemEvent,
    DateTimeOffset CreatedAt);

public record ConcernDetailDto(
    Guid Id,
    string TicketNumber,
    string RecipientType,
    string Category,
    string Priority,
    string Status,
    string Subject,
    string Description,
    Guid? StudentId,
    string? StudentName,
    Guid? SectionId,
    string ParentDisplayName,
    bool IsAnonymous,
    bool IsEscalated,
    DateTimeOffset? EscalatedAt,
    string? EscalationReason,
    bool CallbackRequested,
    string? CallbackMode,
    string? PreferredCallbackSlot,
    DateTimeOffset? CallbackScheduledAt,
    string? CallbackNotes,
    List<string> AttachmentUrls,
    bool CanParentEscalate,
    bool CanParentReopen,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset? ClosedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    List<ConcernMessageDto> Messages);

public record ConcernSlaSummaryDto(
    int EscalatedCount,
    int AutoClosedCount);
