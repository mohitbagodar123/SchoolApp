using School.Attendance.Domain.Enums;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;

namespace School.Attendance.Application.Common;

public static class StaffAttendanceClassifier
{
    public static StaffAttendanceStatus ClassifyArrival(
        DateTimeOffset checkInAt,
        StaffAttendanceSettingsDto settings,
        string? timeZoneId = "Asia/Kolkata")
    {
        var tz = ResolveTimeZone(timeZoneId);
        var localTime = TimeZoneInfo.ConvertTime(checkInAt, tz).TimeOfDay;

        if (localTime >= settings.HalfDayCutOffTime)
        {
            return StaffAttendanceStatus.HalfDay;
        }

        var lateThreshold = settings.StaffCheckInTime.Add(TimeSpan.FromMinutes(settings.GracePeriodMinutes));
        if (localTime > lateThreshold)
        {
            return StaffAttendanceStatus.Late;
        }

        return StaffAttendanceStatus.Present;
    }

    public static DateOnly GetSchoolLocalDate(DateTimeOffset timestamp, string? timeZoneId = "Asia/Kolkata")
    {
        var tz = ResolveTimeZone(timeZoneId);
        var local = TimeZoneInfo.ConvertTime(timestamp, tz);
        return DateOnly.FromDateTime(local.DateTime);
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            // Windows fallback for IANA Asia/Kolkata
            if (timeZoneId == "Asia/Kolkata")
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
                }
                catch
                {
                    return TimeZoneInfo.Utc;
                }
            }
            return TimeZoneInfo.Utc;
        }
    }
}

public static class StaffIdentityResolver
{
    public static async Task<StaffDto?> ResolveCurrentStaffAsync(
        Guid tenantId,
        ICurrentUser currentUser,
        IUserDirectory userDirectory,
        IStaffDirectory staffDirectory,
        CancellationToken ct)
    {
        if (!currentUser.UserId.HasValue || currentUser.UserId.Value == Guid.Empty)
        {
            return null;
        }

        var mobile = await userDirectory.GetUserMobileAsync(currentUser.UserId.Value, ct);
        return await staffDirectory.GetStaffByUserMatchAsync(tenantId, null, mobile, ct);
    }
}
