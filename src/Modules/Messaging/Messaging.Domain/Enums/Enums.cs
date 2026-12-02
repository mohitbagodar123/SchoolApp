namespace School.Messaging.Domain.Enums;

public enum NotificationType
{
    AbsenceAlert = 1,
    AbsenceCorrection = 2,
    MarksPublished = 3,
    ReportCardAvailable = 4,
    Announcement = 5,
    Reminder = 6,
    Otp = 7,
    Emergency = 8,
    LeaveUpdate = 9,
    FeeReminder = 10,
    FeeReceipt = 11,
    HomeworkAssigned = 12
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
    Sms = 2,
    WhatsApp = 3,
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
