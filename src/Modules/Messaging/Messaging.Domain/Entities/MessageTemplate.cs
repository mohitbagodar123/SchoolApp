using School.SharedKernel.Primitives;

namespace School.Messaging.Domain.Entities;

public class MessageTemplate : TenantEntity
{
    protected MessageTemplate() { }

    public string TemplateKey { get; private set; } = string.Empty; // e.g. "absence_alert"
    public string DltTemplateId { get; private set; } = string.Empty; // 19 digits TRAI DLT ID
    public string DltPrincipalEntityId { get; private set; } = string.Empty; // 19 digits PE ID
    public string DltHeaderId { get; private set; } = string.Empty; // 6 char Header/Sender ID e.g. "VDYALA"
    public string Language { get; private set; } = "en";
    public string ContentPattern { get; private set; } = string.Empty;
    public string? HindiPattern { get; private set; }
    public List<string> Parameters { get; private set; } = [];

    public static MessageTemplate Create(
        Guid tenantId,
        string templateKey,
        string dltTemplateId,
        string dltPrincipalEntityId,
        string dltHeaderId,
        string language,
        string contentPattern,
        string? hindiPattern = null,
        List<string>? parameters = null)
    {
        return new MessageTemplate
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            TemplateKey = templateKey.Trim().ToLowerInvariant(),
            DltTemplateId = dltTemplateId.Trim(),
            DltPrincipalEntityId = dltPrincipalEntityId.Trim(),
            DltHeaderId = dltHeaderId.Trim().ToUpperInvariant(),
            Language = language.Trim().ToLowerInvariant(),
            ContentPattern = contentPattern.Trim(),
            HindiPattern = hindiPattern?.Trim(),
            Parameters = parameters ?? [],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public static List<MessageTemplate> CreateStandardDltTemplates(Guid tenantId)
    {
        return
        [
            Create(
                tenantId,
                "absence_alert",
                "1107161829304958001",
                "1101456789012345001",
                "VDYALA",
                "en",
                "Dear Guardian, your ward {student_name} is marked absent on {date}. Regards, {school_name}.",
                "प्रिय अभिभावक, आपका बच्चा {student_name} दिनांक {date} को अनुपस्थित दर्ज किया गया है। विद्यालय: {school_name}।",
                ["student_name", "date", "school_name"]),

            Create(
                tenantId,
                "absence_correction",
                "1107161829304958002",
                "1101456789012345001",
                "VDYALA",
                "en",
                "Dear Guardian, attendance record for {student_name} on {date} has been updated to Present. Regards, {school_name}.",
                "प्रिय अभिभावक, {student_name} की दिनांक {date} की उपस्थिति में सुधार कर उपस्थित दर्ज किया गया है। विद्यालय: {school_name}।",
                ["student_name", "date", "school_name"]),

            Create(
                tenantId,
                "report_card_ready",
                "1107161829304958003",
                "1101456789012345001",
                "VDYALA",
                "en",
                "Report card for {student_name} is now available on Vidyalaya app. Regards, {school_name}.",
                "{student_name} का प्रगति पत्र (Report Card) विद्यालय ऐप पर उपलब्ध है। विद्यालय: {school_name}।",
                ["student_name", "school_name"]),

            Create(
                tenantId,
                "marks_published",
                "1107161829304958004",
                "1101456789012345001",
                "VDYALA",
                "en",
                "Marks for {exam_name} - {subject_name} have been published. Check Vidyalaya app. Regards, {school_name}.",
                "{exam_name} - {subject_name} के परीक्षा परिणाम प्रकाशित कर दिए गए हैं। विद्यालय ऐप देखें। विद्यालय: {school_name}।",
                ["exam_name", "subject_name", "school_name"]),

            Create(
                tenantId,
                "general_circular",
                "1107161829304958005",
                "1101456789012345001",
                "VDYALA",
                "en",
                "Important notice from {school_name}: {title}. Please check the Vidyalaya app for details.",
                "{school_name} से आवश्यक सूचना: {title}। कृपया विवरण के लिए विद्यालय ऐप देखें।",
                ["school_name", "title"])
        ];
    }
}
