namespace School.Messaging.Domain.Enums;

public enum NotificationType
{
    AbsenceAlert = 1,
    AbsenceCorrection = 2,
    MarksPublished = 3,
    ReportCardAvailable = 4,
    Announcement = 5,
    Reminder = 6,
    // Value 7 was OTP; retained as a gap for persisted enum compatibility.
    Emergency = 8,
    LeaveUpdate = 9,
    FeeReminder = 10,
    FeeReceipt = 11,
    HomeworkAssigned = 12,
    ConcernUpdate = 13
}

public enum NotificationPriority
{
    Critical = 1,
    Default = 2,
    Bulk = 3
}

public enum NotificationStatus
{
    Draft = 1,
    Scheduled = 2,
    Processing = 3,
    Completed = 4,
    Cancelled = 5
}

public enum AudienceType
{
    Student = 1,
    Section = 2,
    ClassRoom = 3,
    Role = 4,
    School = 5,
    Individual = 6
}

public enum DeliveryChannel
{
    Push = 1,
    // Values 2 and 3 were SMS and WhatsApp; retained as gaps for persisted enum compatibility.
    InApp = 4
}

public enum DeliveryStatus
{
    Queued = 1,
    Dispatched = 2,
    Delivered = 3,
    Read = 4,
    Failed = 5,
    Dead = 6
}
