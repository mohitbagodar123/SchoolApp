using School.Tenancy.Contracts;

namespace School.Attendance.Application.Common;

internal static class AttendanceCutOffHelper
{
    private const string DefaultTimeZoneId = "Asia/Kolkata";

    public static async Task<TimeSpan> GetLocalTimeOfDayAsync(
        ITenantService? tenantService,
        Guid tenantId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var tzId = DefaultTimeZoneId;
        if (tenantService is not null)
        {
            var school = await tenantService.GetSchoolByIdAsync(tenantId, cancellationToken).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(school?.TimeZone))
            {
                tzId = school.TimeZone;
            }
        }

        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(tzId);
            return TimeZoneInfo.ConvertTime(utcNow, tz).TimeOfDay;
        }
        catch (TimeZoneNotFoundException)
        {
            return utcNow.ToOffset(TimeSpan.FromHours(5.5)).TimeOfDay;
        }
    }
}
