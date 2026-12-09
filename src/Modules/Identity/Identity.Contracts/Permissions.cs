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
    public const string StaffRead = "staff.read";
    public const string StaffManage = "staff.manage";
    public const string SensitiveRead = "records.sensitive.read";
    public const string PromotionDraft = "records.promotion.draft";
    public const string PromotionExecute = "records.promotion.execute";
    public const string CertificatesIssue = "records.certificates.issue";

    // Attendance
    public const string AttendanceMark = "attendance.mark";
    public const string AttendanceEditAfterCutoff = "attendance.edit.afterCutoff";
    public const string AttendanceRead = "attendance.read";
    public const string AttendanceReport = "attendance.report";
    public const string LeaveRequest = "attendance.leave.request";
    public const string LeaveDecide = "attendance.leave.decide";

    // Academics & Marks
    public const string ExamsManage = "exams.manage";
    public const string MarksRead = "marks.read";
    public const string MarksEnter = "marks.enter";
    public const string MarksSubmit = "marks.submit";
    public const string MarksApprove = "marks.approve";
    public const string MarksPublish = "marks.publish";
    public const string MarksReopen = "marks.reopen";
    public const string ReportCardsRead = "reportcards.read";
    public const string HomeworkPublish = "academics.homework.publish";
    public const string HomeworkRead = "academics.homework.read";

    // Messaging & Notifications
    public const string MessagesSendSection = "messages.send.section";
    public const string MessagesSendSchool = "messages.send.school";
    public const string MessagesStats = "messages.stats";
    public const string InboxRead = "inbox.read";
    public const string ConcernsSubmit = "concerns.submit";
    public const string ConcernsReadOwn = "concerns.read.own";
    public const string ConcernsManage = "concerns.manage";

    // Audit & Dashboard
    public const string AuditRead = "audit.read";
    public const string DashboardRead = "dashboard.read";

    // Fees & Payments
    public const string FeesManage = "fees.manage";
    public const string FeesRead = "fees.read";
    public const string FeesPay = "fees.pay";

    // Staff Attendance & Payroll
    public const string StaffAttendanceSelf = "staff_attendance.self";
    public const string StaffAttendanceManage = "staff_attendance.manage";
    public const string PayrollView = "payroll.view";
    public const string PayrollManage = "payroll.manage";
    public const string PayrollFinalize = "payroll.finalize";

    // Platform SuperAdmin
    public const string PlatformSchoolsManage = "platform.schools.manage";

    private static readonly Dictionary<string, HashSet<string>> RolePermissions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SchoolAdmin"] =
        [
            SchoolManage, ImportRun, StudentsRead, StudentsWrite, StaffRead, StaffManage, SensitiveRead,
            AttendanceMark, AttendanceEditAfterCutoff, AttendanceRead, AttendanceReport, LeaveRequest, LeaveDecide,
            ExamsManage, MarksRead, MarksApprove, MarksPublish, MarksReopen, ReportCardsRead, HomeworkPublish, HomeworkRead,
            MessagesSendSection, MessagesSendSchool, MessagesStats, InboxRead, ConcernsManage,
            AuditRead, DashboardRead, FeesManage, FeesRead, FeesPay,
            StaffAttendanceSelf, StaffAttendanceManage, PayrollView, PayrollManage, PayrollFinalize,
            PromotionDraft, PromotionExecute, CertificatesIssue
        ],
        ["Teacher"] =
        [
            StudentsRead, StaffRead, AttendanceMark, AttendanceRead, AttendanceReport, LeaveRequest, LeaveDecide,
            MarksRead, MarksEnter, MarksSubmit, ReportCardsRead, HomeworkPublish, HomeworkRead,
            MessagesSendSection, MessagesStats, InboxRead, ConcernsManage, DashboardRead,
            StaffAttendanceSelf, PromotionDraft
        ],
        ["Principal"] =
        [
            SchoolManage, ImportRun, StudentsRead, StudentsWrite, StaffRead, StaffManage, SensitiveRead,
            AttendanceMark, AttendanceEditAfterCutoff, AttendanceRead, AttendanceReport, LeaveRequest, LeaveDecide,
            ExamsManage, MarksRead, MarksApprove, MarksPublish, MarksReopen, ReportCardsRead, HomeworkPublish, HomeworkRead,
            MessagesSendSection, MessagesSendSchool, MessagesStats, InboxRead, ConcernsManage,
            AuditRead, DashboardRead, FeesManage, FeesRead, FeesPay,
            StaffAttendanceSelf, StaffAttendanceManage, PayrollView, PayrollManage, PayrollFinalize,
            PromotionDraft, PromotionExecute, CertificatesIssue
        ],
        ["Accountant"] =
        [
            StaffRead, FeesManage, FeesRead, StaffAttendanceSelf, PayrollView, PayrollManage, DashboardRead,
            InboxRead, ConcernsManage
        ],
        ["Parent"] =
        [
            StudentsRead, AttendanceRead, LeaveRequest, ReportCardsRead, HomeworkRead, InboxRead,
            ConcernsSubmit, ConcernsReadOwn, FeesRead, FeesPay
        ],
        ["Student"] =
        [
            StudentsRead, AttendanceRead, ReportCardsRead, HomeworkRead, InboxRead, FeesRead
        ],
        ["SuperAdmin"] =
        [
            PlatformSchoolsManage, AuditRead, DashboardRead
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
