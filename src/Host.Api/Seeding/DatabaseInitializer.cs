using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using School.Academics.Infrastructure.Persistence;
using School.Attendance.Infrastructure.Persistence;
using School.Audit.Infrastructure.Persistence;
using School.Dashboard.Infrastructure.Persistence;
using School.Fees.Infrastructure.Persistence;
using School.Identity.Infrastructure.Persistence;
using School.Messaging.Infrastructure.Persistence;
using School.Payroll.Infrastructure.Persistence;
using School.Records.Infrastructure.Persistence;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.Tenancy.Infrastructure.Persistence;

namespace School.Host.Api.Seeding;

public static class DatabaseInitializer
{
    public static async Task<List<string>> InitializeAsync(IServiceProvider sp, IConfiguration configuration)
    {
        var ownerConn = configuration.GetConnectionString("Owner")
            ?? "Host=localhost;Port=5432;Database=vidyalaya_dev;Username=school_owner;Password=school_owner_dev;";

        using var scope = sp.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();

        var createdSchemas = new List<string>();

        await EnsureSchemaTablesAsync("platform", () =>
        {
            var opts = new DbContextOptionsBuilder<PlatformOutboxDbContext>().UseNpgsql(ownerConn).Options;
            return new PlatformOutboxDbContext(opts);
        }, ownerConn, createdSchemas);

        await EnsureSchemaTablesAsync("identity", () =>
        {
            var opts = new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(ownerConn).Options;
            return new IdentityDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        await EnsureSchemaTablesAsync("tenancy", () =>
        {
            var opts = new DbContextOptionsBuilder<TenancyDbContext>().UseNpgsql(ownerConn).Options;
            return new TenancyDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        await EnsureSchemaTablesAsync("records", () =>
        {
            var opts = new DbContextOptionsBuilder<RecordsDbContext>().UseNpgsql(ownerConn).Options;
            return new RecordsDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        await EnsureSchemaTablesAsync("attendance", () =>
        {
            var opts = new DbContextOptionsBuilder<AttendanceDbContext>().UseNpgsql(ownerConn).Options;
            return new AttendanceDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        await EnsureSchemaTablesAsync("academics", () =>
        {
            var opts = new DbContextOptionsBuilder<AcademicsDbContext>().UseNpgsql(ownerConn).Options;
            return new AcademicsDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        await EnsureSchemaTablesAsync("messaging", () =>
        {
            var opts = new DbContextOptionsBuilder<MessagingDbContext>().UseNpgsql(ownerConn).Options;
            return new MessagingDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        await EnsureSchemaTablesAsync("audit", () =>
        {
            var opts = new DbContextOptionsBuilder<AuditDbContext>().UseNpgsql(ownerConn).Options;
            return new AuditDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        await EnsureSchemaTablesAsync("dashboard", () =>
        {
            var opts = new DbContextOptionsBuilder<DashboardDbContext>().UseNpgsql(ownerConn).Options;
            return new DashboardDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        // Sequence, fees schema grants, and tenant RLS
        await using var conn = new NpgsqlConnection(ownerConn);
        await conn.OpenAsync();

        await using (var feesSchemaCmd = conn.CreateCommand())
        {
            feesSchemaCmd.CommandText = """
                DO $$
                BEGIN
                  IF NOT EXISTS (SELECT 1 FROM information_schema.schemata WHERE schema_name = 'fees') THEN
                    CREATE SCHEMA fees AUTHORIZATION school_owner;
                    GRANT USAGE ON SCHEMA fees TO school_app, school_admin_bypass;
                    GRANT CREATE ON SCHEMA fees TO school_owner;
                    ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA fees
                      GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO school_app, school_admin_bypass;
                    ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA fees
                      GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO school_app, school_admin_bypass;
                  END IF;
                END $$;
                """;
            await feesSchemaCmd.ExecuteNonQueryAsync();
        }

        await EnsureSchemaTablesAsync("fees", () =>
        {
            var opts = new DbContextOptionsBuilder<FeesDbContext>().UseNpgsql(ownerConn).Options;
            return new FeesDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        await using (var payrollSchemaCmd = conn.CreateCommand())
        {
            payrollSchemaCmd.CommandText = """
                DO $$
                BEGIN
                  IF NOT EXISTS (SELECT 1 FROM information_schema.schemata WHERE schema_name = 'payroll') THEN
                    CREATE SCHEMA payroll AUTHORIZATION school_owner;
                    GRANT USAGE ON SCHEMA payroll TO school_app, school_admin_bypass;
                    GRANT CREATE ON SCHEMA payroll TO school_owner;
                    ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA payroll
                      GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO school_app, school_admin_bypass;
                    ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA payroll
                      GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO school_app, school_admin_bypass;
                  END IF;
                END $$;
                """;
            await payrollSchemaCmd.ExecuteNonQueryAsync();
        }

        await EnsureSchemaTablesAsync("payroll", () =>
        {
            var opts = new DbContextOptionsBuilder<PayrollDbContext>().UseNpgsql(ownerConn).Options;
            return new PayrollDbContext(opts, tenantContext);
        }, ownerConn, createdSchemas);

        await using (var upgradeCmd = conn.CreateCommand())
        {
            upgradeCmd.CommandText = """
                ALTER TABLE identity.users ADD COLUMN IF NOT EXISTS "MustChangePassword" boolean NOT NULL DEFAULT false;

                CREATE TABLE IF NOT EXISTS dashboard.school_expenses (
                    "Id" uuid NOT NULL,
                    "Title" character varying(200) NOT NULL,
                    "Category" character varying(50) NOT NULL,
                    "Amount" numeric(18,2) NOT NULL,
                    "ExpenseDate" date NOT NULL,
                    "PaymentMode" character varying(40) NOT NULL,
                    "VendorName" character varying(160),
                    "ReferenceNumber" character varying(100),
                    "Notes" character varying(500),
                    "IsVoided" boolean NOT NULL DEFAULT false,
                    "VoidedAt" timestamp with time zone,
                    "VoidReason" character varying(300),
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    CONSTRAINT "PK_school_expenses" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_school_expenses_TenantId_ExpenseDate" ON dashboard.school_expenses ("TenantId", "ExpenseDate");
                CREATE INDEX IF NOT EXISTS "IX_school_expenses_TenantId_Category" ON dashboard.school_expenses ("TenantId", "Category");
                GRANT SELECT, INSERT, UPDATE, DELETE ON dashboard.school_expenses TO school_app, school_admin_bypass;

                CREATE TABLE IF NOT EXISTS attendance.leave_requests (
                    "Id" uuid NOT NULL,
                    "StudentId" uuid NOT NULL,
                    "SectionId" uuid NOT NULL,
                    "StartDate" date NOT NULL,
                    "EndDate" date NOT NULL,
                    "Category" character varying(20) NOT NULL,
                    "Reason" character varying(500) NOT NULL,
                    "AttachmentUrl" character varying(500),
                    "Status" character varying(20) NOT NULL,
                    "RequestedByUserId" uuid NOT NULL,
                    "DecidedByUserId" uuid,
                    "DecidedAt" timestamp with time zone,
                    "DecisionNotes" character varying(500),
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_leave_requests" PRIMARY KEY ("Id")
                );
                ALTER TABLE attendance.leave_requests ALTER COLUMN "CreatedBy" DROP NOT NULL;
                CREATE INDEX IF NOT EXISTS "IX_leave_requests_TenantId_StudentId_StartDate_EndDate"
                    ON attendance.leave_requests ("TenantId", "StudentId", "StartDate", "EndDate");
                CREATE INDEX IF NOT EXISTS "IX_leave_requests_TenantId_SectionId_Status"
                    ON attendance.leave_requests ("TenantId", "SectionId", "Status");

                CREATE TABLE IF NOT EXISTS academics.homework_assignments (
                    "Id" uuid NOT NULL,
                    "SectionId" uuid NOT NULL,
                    "SubjectId" uuid NOT NULL,
                    "SubjectName" character varying(100) NOT NULL,
                    "Title" character varying(120) NOT NULL,
                    "Instructions" character varying(1000) NOT NULL,
                    "AssignedDate" date NOT NULL,
                    "DueDate" date NOT NULL,
                    "AttachmentUrl" character varying(500),
                    "PublishedByUserId" uuid NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_homework_assignments" PRIMARY KEY ("Id")
                );
                ALTER TABLE academics.homework_assignments ALTER COLUMN "CreatedBy" DROP NOT NULL;
                CREATE INDEX IF NOT EXISTS "IX_homework_assignments_TenantId_SectionId_DueDate"
                    ON academics.homework_assignments ("TenantId", "SectionId", "DueDate");

                CREATE TABLE IF NOT EXISTS academics.homework_completions (
                    "Id" uuid NOT NULL,
                    "HomeworkAssignmentId" uuid NOT NULL,
                    "StudentId" uuid NOT NULL,
                    "IsCompleted" boolean NOT NULL,
                    "MarkedAt" timestamp with time zone NOT NULL,
                    "MarkedByUserId" uuid NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_homework_completions" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_homework_completions_homework_assignments_HomeworkAssignmentId"
                        FOREIGN KEY ("HomeworkAssignmentId") REFERENCES academics.homework_assignments ("Id") ON DELETE CASCADE
                );
                ALTER TABLE academics.homework_completions ALTER COLUMN "CreatedBy" DROP NOT NULL;
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_homework_completions_TenantId_HomeworkAssignmentId_StudentId"
                    ON academics.homework_completions ("TenantId", "HomeworkAssignmentId", "StudentId");

                CREATE TABLE IF NOT EXISTS academics.timetable_slots (
                    "Id" uuid NOT NULL,
                    "AcademicYearId" uuid NOT NULL,
                    "ClassRoomId" uuid NOT NULL,
                    "SectionId" uuid NOT NULL,
                    "DayOfWeek" integer NOT NULL,
                    "PeriodNumber" integer NOT NULL,
                    "StartTime" character varying(10) NOT NULL,
                    "EndTime" character varying(10) NOT NULL,
                    "SubjectId" uuid NOT NULL,
                    "SubjectName" character varying(100) NOT NULL,
                    "SubjectCode" character varying(20),
                    "TeacherStaffId" uuid NOT NULL,
                    "TeacherName" character varying(150) NOT NULL,
                    "RoomNumber" character varying(50),
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_timetable_slots" PRIMARY KEY ("Id")
                );
                ALTER TABLE academics.timetable_slots ALTER COLUMN "CreatedBy" DROP NOT NULL;
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_timetable_slots_TenantId_SectionId_DayOfWeek_PeriodNumber"
                    ON academics.timetable_slots ("TenantId", "SectionId", "DayOfWeek", "PeriodNumber");
                CREATE INDEX IF NOT EXISTS "IX_timetable_slots_TenantId_TeacherStaffId_DayOfWeek_PeriodNumber"
                    ON academics.timetable_slots ("TenantId", "TeacherStaffId", "DayOfWeek", "PeriodNumber");

                CREATE TABLE IF NOT EXISTS academics.timetable_schedule_profiles (
                    "Id" uuid NOT NULL,
                    "Name" character varying(100) NOT NULL,
                    "SessionType" character varying(30) NOT NULL,
                    "IsActive" boolean NOT NULL DEFAULT false,
                    "WorkingDays" character varying(30) NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_timetable_schedule_profiles" PRIMARY KEY ("Id")
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_timetable_schedule_profiles_TenantId_Name"
                    ON academics.timetable_schedule_profiles ("TenantId", "Name");

                CREATE TABLE IF NOT EXISTS academics.timetable_period_configs (
                    "Id" uuid NOT NULL,
                    "ScheduleProfileId" uuid NOT NULL,
                    "PeriodNumber" integer NOT NULL,
                    "Label" character varying(50) NOT NULL,
                    "StartTime" character varying(10) NOT NULL,
                    "EndTime" character varying(10) NOT NULL,
                    "BreakAfterLabel" character varying(50),
                    "BreakAfterStartTime" character varying(10),
                    "BreakAfterEndTime" character varying(10),
                    "IsLunchBreak" boolean NOT NULL DEFAULT false,
                    CONSTRAINT "PK_timetable_period_configs" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_timetable_period_configs_timetable_schedule_profiles_ScheduleProfileId"
                        FOREIGN KEY ("ScheduleProfileId") REFERENCES academics.timetable_schedule_profiles ("Id") ON DELETE CASCADE
                );
                GRANT SELECT, INSERT, UPDATE, DELETE ON academics.timetable_schedule_profiles, academics.timetable_period_configs TO school_app, school_admin_bypass;

                CREATE TABLE IF NOT EXISTS academics.teacher_substitutions (
                    "Id" uuid NOT NULL,
                    "Date" date NOT NULL,
                    "TimetableSlotId" uuid,
                    "SectionId" uuid NOT NULL,
                    "PeriodNumber" integer NOT NULL,
                    "SubjectName" character varying(100) NOT NULL,
                    "OriginalTeacherStaffId" uuid NOT NULL,
                    "OriginalTeacherName" character varying(150) NOT NULL,
                    "SubstituteTeacherStaffId" uuid NOT NULL,
                    "SubstituteTeacherName" character varying(150) NOT NULL,
                    "Reason" character varying(250),
                    "Status" character varying(20) NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_teacher_substitutions" PRIMARY KEY ("Id")
                );
                ALTER TABLE academics.teacher_substitutions ADD COLUMN IF NOT EXISTS "TimetableSlotId" uuid;
                ALTER TABLE academics.teacher_substitutions ALTER COLUMN "CreatedBy" DROP NOT NULL;
                ALTER TABLE academics.exam_subjects ADD COLUMN IF NOT EXISTS "ExamDate" date;
                ALTER TABLE academics.exam_subjects ADD COLUMN IF NOT EXISTS "StartTime" character varying(20);
                ALTER TABLE academics.exam_subjects ADD COLUMN IF NOT EXISTS "EndTime" character varying(20);
                ALTER TABLE academics.exam_subjects ADD COLUMN IF NOT EXISTS "RoomNumber" character varying(50);

                ALTER TABLE identity.device_sessions ALTER COLUMN "RowVersion" SET DEFAULT 0;
                ALTER TABLE identity.memberships ALTER COLUMN "RowVersion" SET DEFAULT 0;
                ALTER TABLE identity.users ALTER COLUMN "RowVersion" SET DEFAULT 0;
                CREATE INDEX IF NOT EXISTS "IX_teacher_substitutions_TenantId_Date_SubstituteTeacherStaffId_PeriodNumber"
                    ON academics.teacher_substitutions ("TenantId", "Date", "SubstituteTeacherStaffId", "PeriodNumber");

                CREATE TABLE IF NOT EXISTS records.staff (
                    "Id" uuid NOT NULL,
                    "EmployeeCode" character varying(50) NOT NULL,
                    "FirstName" character varying(100) NOT NULL,
                    "LastName" character varying(100) NOT NULL,
                    "Email" character varying(255) NOT NULL,
                    "Mobile" character varying(20) NOT NULL,
                    "Role" character varying(50) NOT NULL,
                    "Designation" character varying(100),
                    "DeletedAt" timestamp with time zone,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_staff" PRIMARY KEY ("Id")
                );
                ALTER TABLE records.staff ADD COLUMN IF NOT EXISTS "PhotoUrl" character varying(500);
                ALTER TABLE records.staff ALTER COLUMN "CreatedBy" DROP NOT NULL;
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_staff_TenantId_EmployeeCode"
                    ON records.staff ("TenantId", "EmployeeCode");

                CREATE TABLE IF NOT EXISTS records.teaching_assignments (
                    "Id" uuid NOT NULL,
                    "StaffId" uuid NOT NULL,
                    "SectionId" uuid NOT NULL,
                    "SubjectId" uuid,
                    "IsClassTeacher" boolean NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_teaching_assignments" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_teaching_assignments_staff_StaffId"
                        FOREIGN KEY ("StaffId") REFERENCES records.staff ("Id") ON DELETE CASCADE
                );
                ALTER TABLE records.teaching_assignments ALTER COLUMN "CreatedBy" DROP NOT NULL;
                CREATE INDEX IF NOT EXISTS "IX_teaching_assignments_TenantId_StaffId_SectionId_SubjectId"
                    ON records.teaching_assignments ("TenantId", "StaffId", "SectionId", "SubjectId");

                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "CampusLatitude" double precision;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "CampusLongitude" double precision;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "GeofenceRadiusMeters" integer NOT NULL DEFAULT 150;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "RequireStaffCheckOut" boolean NOT NULL DEFAULT false;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "StaffCheckInTime" interval NOT NULL DEFAULT '08:30:00';
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "GracePeriodMinutes" integer NOT NULL DEFAULT 15;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "HalfDayCutOffTime" interval NOT NULL DEFAULT '11:00:00';
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "LatesPerHalfDayDeduction" integer NOT NULL DEFAULT 3;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "PayrollDayBasis" character varying(20) NOT NULL DEFAULT 'CalendarDays';
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "WeeklyOffDays" integer[] NOT NULL DEFAULT ARRAY[0];
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "PrincipalSignaturePath" text;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "PrincipalSignatoryName" text;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "SchoolSealPath" text;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "ExamControllerSignaturePath" text;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "ExamControllerName" text;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "AuthorizedSignatoryPath" text;
                ALTER TABLE tenancy.school_settings ADD COLUMN IF NOT EXISTS "AuthorizedSignatoryName" text;
                ALTER TABLE records.staff ADD COLUMN IF NOT EXISTS "SignaturePath" text;
                ALTER TABLE fees.fee_payments ADD COLUMN IF NOT EXISTS "SubmittedAt" timestamp with time zone;
                ALTER TABLE fees.fee_payments ADD COLUMN IF NOT EXISTS "VerifiedByUserId" uuid;
                ALTER TABLE fees.fee_payments ADD COLUMN IF NOT EXISTS "VerifiedAt" timestamp with time zone;
                ALTER TABLE fees.fee_payments ADD COLUMN IF NOT EXISTS "RejectionReason" character varying(500);
                CREATE INDEX IF NOT EXISTS "IX_fee_payments_TenantId_Status" ON fees.fee_payments ("TenantId", "Status");

                CREATE TABLE IF NOT EXISTS attendance.staff_attendance_records (
                    "Id" uuid NOT NULL,
                    "StaffId" uuid NOT NULL,
                    "Date" date NOT NULL,
                    "Status" character varying(30) NOT NULL,
                    "VerificationStatus" character varying(30) NOT NULL,
                    "CheckInAt" timestamp with time zone,
                    "CheckInLat" double precision,
                    "CheckInLng" double precision,
                    "CheckInAccuracyMeters" double precision,
                    "CheckInDistanceMeters" double precision,
                    "IsCheckInOffline" boolean NOT NULL DEFAULT false,
                    "IsMockLocationDetected" boolean NOT NULL DEFAULT false,
                    "CheckOutAt" timestamp with time zone,
                    "CheckOutLat" double precision,
                    "CheckOutLng" double precision,
                    "CheckOutDistanceMeters" double precision,
                    "OverrideReason" character varying(500),
                    "ApprovedByUserId" uuid,
                    "ApprovedAt" timestamp with time zone,
                    "OpId" uuid,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_staff_attendance_records" PRIMARY KEY ("Id")
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_staff_attendance_records_TenantId_StaffId_Date"
                    ON attendance.staff_attendance_records ("TenantId", "StaffId", "Date");

                CREATE TABLE IF NOT EXISTS attendance.staff_attendance_override_requests (
                    "Id" uuid NOT NULL,
                    "StaffId" uuid NOT NULL,
                    "Date" date NOT NULL,
                    "RequestType" character varying(30) NOT NULL,
                    "Reason" character varying(500) NOT NULL,
                    "CapturedLat" double precision,
                    "CapturedLng" double precision,
                    "DistanceMeters" double precision,
                    "Status" character varying(20) NOT NULL,
                    "DecidedByUserId" uuid,
                    "DecidedAt" timestamp with time zone,
                    "DecisionNotes" character varying(500),
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_staff_attendance_override_requests" PRIMARY KEY ("Id")
                );

                CREATE TABLE IF NOT EXISTS attendance.staff_leave_requests (
                    "Id" uuid NOT NULL,
                    "StaffId" uuid NOT NULL,
                    "StartDate" date NOT NULL,
                    "EndDate" date NOT NULL,
                    "LeaveType" character varying(20) NOT NULL,
                    "IsHalfDay" boolean NOT NULL,
                    "Reason" character varying(500) NOT NULL,
                    "Status" character varying(20) NOT NULL,
                    "RequestedByUserId" uuid NOT NULL,
                    "DecidedByUserId" uuid,
                    "DecidedAt" timestamp with time zone,
                    "DecisionNotes" character varying(500),
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_staff_leave_requests" PRIMARY KEY ("Id")
                );

                CREATE TABLE IF NOT EXISTS attendance.staff_leave_balances (
                    "Id" uuid NOT NULL,
                    "StaffId" uuid NOT NULL,
                    "Year" integer NOT NULL,
                    "LeaveType" character varying(20) NOT NULL,
                    "AllocatedDays" numeric(6,2) NOT NULL,
                    "UsedDays" numeric(6,2) NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_staff_leave_balances" PRIMARY KEY ("Id")
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_staff_leave_balances_TenantId_StaffId_Year_LeaveType"
                    ON attendance.staff_leave_balances ("TenantId", "StaffId", "Year", "LeaveType");

                CREATE TABLE IF NOT EXISTS attendance.school_holidays (
                    "Id" uuid NOT NULL,
                    "Date" date NOT NULL,
                    "Name" character varying(150) NOT NULL,
                    "IsPaidHoliday" boolean NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_school_holidays" PRIMARY KEY ("Id")
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_school_holidays_TenantId_Date"
                    ON attendance.school_holidays ("TenantId", "Date");

                CREATE TABLE IF NOT EXISTS records.promotion_batches (
                    "Id" uuid NOT NULL,
                    "SourceAcademicYearId" uuid NOT NULL,
                    "TargetAcademicYearId" uuid NOT NULL,
                    "SourceSectionId" uuid NOT NULL,
                    "RollNumberStrategy" character varying(20) NOT NULL,
                    "Status" character varying(20) NOT NULL,
                    "ExecutedByUserId" uuid,
                    "ExecutedAt" timestamp with time zone,
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_promotion_batches" PRIMARY KEY ("Id")
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_promotion_batches_TenantId_SourceAcademicYearId_TargetAcademicYearId_SourceSectionId"
                    ON records.promotion_batches ("TenantId", "SourceAcademicYearId", "TargetAcademicYearId", "SourceSectionId");

                CREATE TABLE IF NOT EXISTS records.promotion_decisions (
                    "Id" uuid NOT NULL,
                    "BatchId" uuid NOT NULL,
                    "StudentId" uuid NOT NULL,
                    "StudentName" character varying(200) NOT NULL,
                    "AdmissionNumber" character varying(50) NOT NULL,
                    "AnnualPercentage" numeric(5,2) NOT NULL,
                    "AttendancePercentage" numeric(5,2) NOT NULL,
                    "MeritRank" integer NOT NULL,
                    "PendingFeeDues" numeric(14,2) NOT NULL,
                    "Outcome" character varying(20) NOT NULL,
                    "TargetClassRoomId" uuid,
                    "TargetSectionId" uuid,
                    "NewRollNumber" character varying(20),
                    "Remarks" character varying(300),
                    "TenantId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_promotion_decisions" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_promotion_decisions_promotion_batches_BatchId"
                        FOREIGN KEY ("BatchId") REFERENCES records.promotion_batches ("Id") ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_promotion_decisions_TenantId_BatchId_StudentId"
                    ON records.promotion_decisions ("TenantId", "BatchId", "StudentId");

                CREATE TABLE IF NOT EXISTS identity.device_tokens (
                    "Id" uuid NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "UserId" uuid NOT NULL,
                    "Token" character varying(512) NOT NULL,
                    "Platform" character varying(32) NOT NULL,
                    "DeviceName" character varying(128) NOT NULL,
                    "IsActive" boolean NOT NULL DEFAULT true,
                    "LastSeenAt" timestamp with time zone NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_device_tokens" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_device_tokens_TenantId_UserId_IsActive"
                    ON identity.device_tokens ("TenantId", "UserId", "IsActive");
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_device_tokens_TenantId_UserId_Token"
                    ON identity.device_tokens ("TenantId", "UserId", "Token");

                ALTER TABLE messaging.notifications
                    ADD COLUMN IF NOT EXISTS "TargetRoute" character varying(256),
                    ADD COLUMN IF NOT EXISTS "Metadata" text;
                CREATE INDEX IF NOT EXISTS "IX_deliveries_TenantId_RecipientId_ReadAt_CreatedAt"
                    ON messaging.deliveries ("TenantId", "RecipientId", "ReadAt", "CreatedAt" DESC);

                CREATE TABLE IF NOT EXISTS messaging.concerns (
                    "Id" uuid NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "OperationId" uuid NOT NULL,
                    "TicketNumber" character varying(24) NOT NULL,
                    "SubmittedByUserId" uuid NOT NULL,
                    "StudentId" uuid,
                    "SectionId" uuid,
                    "RecipientType" integer NOT NULL,
                    "AssignedStaffUserId" uuid,
                    "Category" integer NOT NULL,
                    "Priority" integer NOT NULL,
                    "Status" integer NOT NULL,
                    "Subject" character varying(160) NOT NULL,
                    "Description" character varying(2000) NOT NULL,
                    "IsAnonymous" boolean NOT NULL DEFAULT false,
                    "IsEscalated" boolean NOT NULL DEFAULT false,
                    "EscalatedAt" timestamp with time zone,
                    "EscalationReason" character varying(500),
                    "CallbackRequested" boolean NOT NULL DEFAULT false,
                    "CallbackMode" integer,
                    "PreferredCallbackSlot" character varying(64),
                    "CallbackScheduledAt" timestamp with time zone,
                    "CallbackNotes" character varying(300),
                    "AttachmentUrls" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    "FirstStaffReplyAt" timestamp with time zone,
                    "ResolvedAt" timestamp with time zone,
                    "ClosedAt" timestamp with time zone,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    CONSTRAINT "PK_concerns" PRIMARY KEY ("Id")
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_concerns_TenantId_OperationId"
                    ON messaging.concerns ("TenantId", "OperationId");
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_concerns_TenantId_TicketNumber"
                    ON messaging.concerns ("TenantId", "TicketNumber");
                CREATE INDEX IF NOT EXISTS "IX_concerns_TenantId_SubmittedByUserId_CreatedAt"
                    ON messaging.concerns ("TenantId", "SubmittedByUserId", "CreatedAt" DESC);
                CREATE INDEX IF NOT EXISTS "IX_concerns_TenantId_Status_AssignedStaffUserId"
                    ON messaging.concerns ("TenantId", "Status", "AssignedStaffUserId");

                CREATE TABLE IF NOT EXISTS messaging.concern_messages (
                    "Id" uuid NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "ConcernId" uuid NOT NULL,
                    "OperationId" uuid NOT NULL,
                    "SenderUserId" uuid NOT NULL,
                    "SenderRole" character varying(32) NOT NULL,
                    "SenderDisplayName" character varying(120) NOT NULL,
                    "Body" character varying(2000) NOT NULL,
                    "AttachmentUrls" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    "IsInternalNote" boolean NOT NULL DEFAULT false,
                    "IsSystemEvent" boolean NOT NULL DEFAULT false,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    CONSTRAINT "PK_concern_messages" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_concern_messages_concerns_ConcernId"
                        FOREIGN KEY ("ConcernId") REFERENCES messaging.concerns ("Id") ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_concern_messages_TenantId_OperationId"
                    ON messaging.concern_messages ("TenantId", "OperationId");
                CREATE INDEX IF NOT EXISTS "IX_concern_messages_TenantId_ConcernId_CreatedAt"
                    ON messaging.concern_messages ("TenantId", "ConcernId", "CreatedAt");

                ALTER TABLE IF EXISTS tenancy.schools
                    ADD COLUMN IF NOT EXISTS "PaymentMode" character varying(30) NOT NULL DEFAULT 'None',
                    ADD COLUMN IF NOT EXISTS "PaymentStatus" character varying(20) NOT NULL DEFAULT 'Pending',
                    ADD COLUMN IF NOT EXISTS "SubscriptionPlan" character varying(50) NOT NULL DEFAULT 'Standard',
                    ADD COLUMN IF NOT EXISTS "BillingCycle" character varying(20) NOT NULL DEFAULT 'Annual',
                    ADD COLUMN IF NOT EXISTS "SubscriptionAmount" numeric(12,2) NOT NULL DEFAULT 0,
                    ADD COLUMN IF NOT EXISTS "LastPaymentDate" date,
                    ADD COLUMN IF NOT EXISTS "NextDueDate" date,
                    ADD COLUMN IF NOT EXISTS "PaymentReference" character varying(120),
                    ADD COLUMN IF NOT EXISTS "BillingNotes" character varying(500);

                CREATE TABLE IF NOT EXISTS tenancy.school_payments (
                    "Id" uuid NOT NULL,
                    "SchoolId" uuid NOT NULL,
                    "Amount" numeric(12,2) NOT NULL,
                    "PaymentMode" character varying(30) NOT NULL,
                    "PaymentStatus" character varying(20) NOT NULL DEFAULT 'Paid',
                    "PaidOn" date NOT NULL,
                    "PeriodLabel" character varying(80),
                    "ReferenceNumber" character varying(120),
                    "Notes" character varying(500),
                    "RecordedByUserId" uuid,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_school_payments" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_school_payments_schools_SchoolId"
                        FOREIGN KEY ("SchoolId") REFERENCES tenancy.schools ("Id") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_school_payments_SchoolId_PaidOn"
                    ON tenancy.school_payments ("SchoolId", "PaidOn" DESC);
                GRANT SELECT, INSERT, UPDATE, DELETE
                    ON tenancy.school_payments
                    TO school_app, school_admin_bypass;

                CREATE INDEX IF NOT EXISTS "IX_audit_logs_Action_Timestamp"
                    ON audit.audit_logs ("Action", "Timestamp" DESC);

                CREATE TABLE IF NOT EXISTS tenancy.class_subjects (
                    "Id" uuid NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "ClassRoomId" uuid NOT NULL,
                    "SubjectId" uuid NOT NULL,
                    "IsElective" boolean NOT NULL DEFAULT false,
                    "DisplayOrder" integer NOT NULL DEFAULT 0,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_class_subjects" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_class_subjects_classes_ClassRoomId"
                        FOREIGN KEY ("ClassRoomId") REFERENCES tenancy.classes ("Id") ON DELETE CASCADE,
                    CONSTRAINT "FK_class_subjects_subjects_SubjectId"
                        FOREIGN KEY ("SubjectId") REFERENCES tenancy.subjects ("Id") ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_class_subjects_TenantId_ClassRoomId_SubjectId"
                    ON tenancy.class_subjects ("TenantId", "ClassRoomId", "SubjectId");
                GRANT SELECT, INSERT, UPDATE, DELETE
                    ON tenancy.class_subjects
                    TO school_app, school_admin_bypass;

                CREATE TABLE IF NOT EXISTS records.student_electives (
                    "Id" uuid NOT NULL,
                    "TenantId" uuid NOT NULL,
                    "StudentId" uuid NOT NULL,
                    "SubjectId" uuid NOT NULL,
                    "AcademicYearId" uuid NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    "CreatedBy" uuid,
                    "RowVersion" bigint NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_student_electives" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_student_electives_students_StudentId"
                        FOREIGN KEY ("StudentId") REFERENCES records.students ("Id") ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_student_electives_TenantId_StudentId_SubjectId_AcademicYearId"
                    ON records.student_electives ("TenantId", "StudentId", "SubjectId", "AcademicYearId");
                GRANT SELECT, INSERT, UPDATE, DELETE
                    ON records.student_electives
                    TO school_app, school_admin_bypass;
                """;
            await upgradeCmd.ExecuteNonQueryAsync();
        }

        await using (var seqCmd = conn.CreateCommand())
        {
            seqCmd.CommandText = """
                CREATE SEQUENCE IF NOT EXISTS attendance.sync_seq_generator START WITH 1 INCREMENT BY 1;
                GRANT USAGE, SELECT, UPDATE ON SEQUENCE attendance.sync_seq_generator TO school_app, school_admin_bypass;
                """;
            await seqCmd.ExecuteNonQueryAsync();
        }

        await using (var rlsCmd = conn.CreateCommand())
        {
            rlsCmd.CommandText = """
                DO $$
                DECLARE r record;
                DECLARE tbl text;
                BEGIN
                  FOR r IN
                    SELECT c.table_schema, c.table_name, c.column_name
                    FROM information_schema.columns c
                    JOIN information_schema.tables t
                      ON t.table_schema = c.table_schema AND t.table_name = c.table_name
                    WHERE c.column_name IN ('tenant_id', 'TenantId')
                      AND t.table_type = 'BASE TABLE'
                      AND c.table_schema IN ('tenancy', 'records', 'attendance', 'academics', 'messaging', 'audit', 'dashboard', 'fees', 'payroll')
                  LOOP
                    tbl := quote_ident(r.table_schema) || '.' || quote_ident(r.table_name);
                    PERFORM platform.apply_tenant_rls(tbl);
                  END LOOP;
                END $$;
                """;
            await rlsCmd.ExecuteNonQueryAsync();
        }

        await SeedSuperAdminFromConfigAsync(sp, configuration);

        return createdSchemas;
    }

    public static async Task SeedSuperAdminFromConfigAsync(IServiceProvider sp, IConfiguration configuration)
    {
        var email = configuration["SuperAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = configuration["SuperAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var ownerConn = configuration.GetConnectionString("Owner");
        if (!string.IsNullOrWhiteSpace(ownerConn))
        {
            await using var conn = new NpgsqlConnection(ownerConn);
            await conn.OpenAsync();
            await using var alterCmd = conn.CreateCommand();
            alterCmd.CommandText = """
                ALTER TABLE IF EXISTS identity.users
                ADD COLUMN IF NOT EXISTS "MustChangePassword" boolean NOT NULL DEFAULT false;
                """;
            await alterCmd.ExecuteNonQueryAsync();
        }

        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetService<IdentityDbContext>();
        var hasher = scope.ServiceProvider.GetService<School.Identity.Application.Common.IPasswordHasher>();
        if (db is null || hasher is null)
        {
            return;
        }

        var mobile = configuration["SuperAdmin:Mobile"]?.Trim();
        if (string.IsNullOrWhiteSpace(mobile))
        {
            mobile = "+910000000000";
        }

        var now = DateTimeOffset.UtcNow;
        var existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (existing is null)
        {
            db.Users.Add(new School.Identity.Domain.Entities.User
            {
                Id = Guid.CreateVersion7(),
                Email = email,
                Mobile = mobile,
                PasswordHash = hasher.HashPassword(password),
                IsSuperAdmin = true,
                MustChangePassword = false,
                PermissionVersion = 1,
                CreatedAt = now,
                UpdatedAt = now
            });
        }
        else
        {
            existing.IsSuperAdmin = true;
            existing.MustChangePassword = false;
            existing.PasswordHash = hasher.HashPassword(password);
            existing.UpdatedAt = now;
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureSchemaTablesAsync(
        string schemaName,
        Func<DbContext> contextFactory,
        string ownerConnectionString,
        List<string> createdSchemas)
    {
        await using var conn = new NpgsqlConnection(ownerConnectionString);
        await conn.OpenAsync();

        await using var checkCmd = conn.CreateCommand();
        checkCmd.CommandText = """
            SELECT EXISTS (
                SELECT 1
                FROM information_schema.tables
                WHERE table_schema = @schema
                  AND table_type = 'BASE TABLE'
            );
            """;
        checkCmd.Parameters.AddWithValue("schema", schemaName);
        var hasTables = (bool)(await checkCmd.ExecuteScalarAsync() ?? false);

        if (hasTables)
        {
            return;
        }

        await using var db = contextFactory();
        var creator = db.GetService<IRelationalDatabaseCreator>();
        await creator.CreateTablesAsync();
        createdSchemas.Add(schemaName);
    }
}
