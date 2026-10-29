namespace School.Attendance.Domain.Enums;

public enum AttendanceStatus
{
    Present = 1,
    Absent = 2,
    Late = 3,
    HalfDay = 4,
    Excused = 5
}

public enum AttendanceSessionStatus
{
    Draft = 1,
    Submitted = 2,
    Locked = 3
}

public enum EditRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum SyncOpStatus
{
    Applied = 1,
    Duplicate = 2,
    Rejected = 3,
    Conflict = 4
}
