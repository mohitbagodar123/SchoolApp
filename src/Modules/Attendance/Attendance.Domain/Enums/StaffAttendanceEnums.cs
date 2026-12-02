namespace School.Attendance.Domain.Enums;

public enum StaffAttendanceStatus
{
    Present = 1,
    Late = 2,
    HalfDay = 3,
    OnLeave = 4,
    Absent = 5,
    OnDuty = 6,
    PendingVerification = 7
}

public enum StaffVerificationStatus
{
    Verified = 1,
    PendingReview = 2,
    Approved = 3,
    Rejected = 4
}

public enum StaffOverrideRequestType
{
    OutsideGeofence = 1,
    OnDuty = 2,
    ManualCorrection = 3
}

public enum StaffLeaveType
{
    Casual = 1,
    Sick = 2,
    Earned = 3,
    UnpaidLop = 4
}
