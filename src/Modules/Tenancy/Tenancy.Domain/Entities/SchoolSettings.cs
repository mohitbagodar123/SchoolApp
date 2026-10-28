using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class SchoolSettings : TenantEntity
{
    public string AttendanceMode { get; set; } = "Daily"; // Daily, PeriodWise
    public TimeSpan CutOffTime { get; set; } = new(11, 0, 0); // 11:00 AM default
    public string GradingScheme { get; set; } = "Percentage"; // Percentage, GPA, LetterGrade
    public bool SmsFallbackEnabled { get; set; } = true;
    public List<string> SupportedLanguages { get; set; } = ["en", "hi"];

    public void Update(
        string attendanceMode,
        TimeSpan cutOffTime,
        string gradingScheme,
        bool smsFallbackEnabled,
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
        SmsFallbackEnabled = smsFallbackEnabled;
        SupportedLanguages = supportedLanguages;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
