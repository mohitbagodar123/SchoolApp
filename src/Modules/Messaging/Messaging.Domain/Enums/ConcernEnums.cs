namespace School.Messaging.Domain.Enums;

public enum ConcernRecipientType
{
    ClassTeacher = 1,
    Principal = 2,
    SchoolOffice = 3
}

public enum ConcernCategory
{
    Academic = 1,
    Attendance = 2,
    Fees = 3,
    Transport = 4,
    Safety = 5,
    Facilities = 6,
    Other = 7
}

public enum ConcernPriority
{
    Normal = 1,
    Urgent = 2
}

public enum ConcernStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4
}

public enum CallbackMode
{
    PhoneCall = 1,
    InPersonVisit = 2
}
