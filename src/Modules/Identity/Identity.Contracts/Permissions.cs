namespace School.Identity.Contracts;

public interface IPermissionChecker
{
    bool HasPermission(string role, string permission);
    bool HasPermission(string permission);
}

public static class Permissions
{
    // Tenancy & Administration
    public const string SchoolManage = "school.manage";
    public const string ImportRun = "import.run";

    // Student & Staff Records
    public const string StudentsRead = "students.read";
    public const string StudentsWrite = "students.write";
    public const string SensitiveRead = "records.sensitive.read";

    // Attendance
    public const string AttendanceMark = "attendance.mark";
    public const string AttendanceEditAfterCutoff = "attendance.edit.afterCutoff";
    public const string AttendanceRead = "attendance.read";
    public const string AttendanceReport = "attendance.report";

    // Academics & Marks
    public const string ExamsManage = "exams.manage";
    public const string MarksEnter = "marks.enter";
    public const string MarksSubmit = "marks.submit";
    public const string MarksApprove = "marks.approve";
    public const string MarksPublish = "marks.publish";
    public const string MarksReopen = "marks.reopen";
    public const string ReportCardsRead = "reportcards.read";

    // Messaging & Notifications
    public const string MessagesSendSection = "messages.send.section";
    public const string MessagesSendSchool = "messages.send.school";
    public const string MessagesStats = "messages.stats";
    public const string InboxRead = "inbox.read";

    // Audit & Dashboard
    public const string AuditRead = "audit.read";
    public const string DashboardRead = "dashboard.read";

    // Platform SuperAdmin
    public const string PlatformSchoolsManage = "platform.schools.manage";
    public const string PlatformSmsManage = "platform.sms.manage";

    private static readonly Dictionary<string, HashSet<string>> RolePermissions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SchoolAdmin"] =
        [
            SchoolManage, ImportRun, StudentsRead, StudentsWrite, SensitiveRead,
            AttendanceMark, AttendanceEditAfterCutoff, AttendanceRead, AttendanceReport,
            ExamsManage, MarksApprove, MarksPublish, MarksReopen, ReportCardsRead,
            MessagesSendSection, MessagesSendSchool, MessagesStats, InboxRead,
            AuditRead, DashboardRead
        ],
        ["Teacher"] =
        [
            StudentsRead, AttendanceMark, AttendanceRead, AttendanceReport,
            MarksEnter, MarksSubmit, MarksApprove, ReportCardsRead,
            MessagesSendSection, MessagesStats, InboxRead, DashboardRead
        ],
        ["Parent"] =
        [
            StudentsRead, AttendanceRead, ReportCardsRead, InboxRead
        ],
        ["Student"] =
        [
            StudentsRead, AttendanceRead, ReportCardsRead, InboxRead
        ],
        ["SuperAdmin"] =
        [
            PlatformSchoolsManage, PlatformSmsManage, AuditRead, DashboardRead
        ]
    };

    public static bool IsGranted(string role, string permission)
    {
        if (string.IsNullOrWhiteSpace(role) || string.IsNullOrWhiteSpace(permission))
        {
            return false;
        }

        if (RolePermissions.TryGetValue(role, out var permissions))
        {
            return permissions.Contains(permission);
        }

        return false;
    }
}
