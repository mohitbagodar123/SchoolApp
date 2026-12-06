using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class SchoolSettings : TenantEntity
{
    public string AttendanceMode { get; set; } = "Daily"; // Daily, PeriodWise
    public TimeSpan CutOffTime { get; set; } = new(11, 0, 0); // 11:00 AM default
    public string GradingScheme { get; set; } = "Percentage"; // Percentage, GPA, LetterGrade
    public List<string> SupportedLanguages { get; set; } = ["en", "hi"];

    // Staff Geofence, Shift & Payroll Settings
    public double? CampusLatitude { get; set; }
    public double? CampusLongitude { get; set; }
    public int GeofenceRadiusMeters { get; set; } = 150;
    public bool RequireStaffCheckOut { get; set; }
    public TimeSpan StaffCheckInTime { get; set; } = new(8, 30, 0);
    public int GracePeriodMinutes { get; set; } = 15;
    public TimeSpan HalfDayCutOffTime { get; set; } = new(11, 0, 0);
    public int LatesPerHalfDayDeduction { get; set; } = 3;
    public string PayrollDayBasis { get; set; } = "CalendarDays"; // CalendarDays, Fixed30, WorkingDays
    public List<DayOfWeek> WeeklyOffDays { get; set; } = [DayOfWeek.Sunday];

    // Official School Signatures & Seal
    public string? PrincipalSignaturePath { get; set; }
    public string? PrincipalSignatoryName { get; set; }
    public string? SchoolSealPath { get; set; }
    public string? ExamControllerSignaturePath { get; set; }
    public string? ExamControllerName { get; set; }
    public string? AuthorizedSignatoryPath { get; set; }
    public string? AuthorizedSignatoryName { get; set; }

    public void Update(
        string attendanceMode,
        TimeSpan cutOffTime,
        string gradingScheme,
        List<string> supportedLanguages)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(attendanceMode);
        ArgumentException.ThrowIfNullOrWhiteSpace(gradingScheme);
        ArgumentNullException.ThrowIfNull(supportedLanguages);

        if (supportedLanguages.Count == 0)
        {
            throw new ArgumentException("At least one supported language must be specified.", nameof(supportedLanguages));
        }

        AttendanceMode = attendanceMode;
        CutOffTime = cutOffTime;
        GradingScheme = gradingScheme;
        SupportedLanguages = supportedLanguages;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateStaffAttendanceSettings(
        double? campusLatitude,
        double? campusLongitude,
        int geofenceRadiusMeters,
        bool requireStaffCheckOut,
        TimeSpan staffCheckInTime,
        int gracePeriodMinutes,
        TimeSpan halfDayCutOffTime,
        int latesPerHalfDayDeduction,
        string payrollDayBasis,
        List<DayOfWeek> weeklyOffDays)
    {
        if (campusLatitude.HasValue != campusLongitude.HasValue)
        {
            throw new ArgumentException("Both campus latitude and longitude must be provided together.");
        }

        if (campusLatitude is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(campusLatitude), "Latitude must be between -90 and 90.");
        }

        if (campusLongitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(campusLongitude), "Longitude must be between -180 and 180.");
        }

        if (geofenceRadiusMeters is < 20 or > 5000)
        {
            throw new ArgumentOutOfRangeException(nameof(geofenceRadiusMeters), "Geofence radius must be between 20 and 5000 meters.");
        }

        if (gracePeriodMinutes is < 0 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(gracePeriodMinutes), "Grace period must be between 0 and 180 minutes.");
        }

        if (latesPerHalfDayDeduction is < 0 or > 31)
        {
            throw new ArgumentOutOfRangeException(nameof(latesPerHalfDayDeduction), "Lates per half-day deduction must be between 0 and 31.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(payrollDayBasis);
        ArgumentNullException.ThrowIfNull(weeklyOffDays);

        CampusLatitude = campusLatitude;
        CampusLongitude = campusLongitude;
        GeofenceRadiusMeters = geofenceRadiusMeters;
        RequireStaffCheckOut = requireStaffCheckOut;
        StaffCheckInTime = staffCheckInTime;
        GracePeriodMinutes = gracePeriodMinutes;
        HalfDayCutOffTime = halfDayCutOffTime;
        LatesPerHalfDayDeduction = latesPerHalfDayDeduction;
        PayrollDayBasis = payrollDayBasis;
        WeeklyOffDays = weeklyOffDays.Distinct().ToList();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
