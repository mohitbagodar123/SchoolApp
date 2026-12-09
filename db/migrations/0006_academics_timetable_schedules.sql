-- ==============================================================================
-- 0006_academics_timetable_schedules.sql
-- Adds school-wide configurable timetable schedule profiles (Regular, Morning/Summer,
-- Custom) and period/break definitions with PostgreSQL RLS.
-- ==============================================================================

CREATE TABLE IF NOT EXISTS academics.timetable_schedule_profiles (
    "Id" uuid NOT NULL,
    "Name" character varying(100) NOT NULL,
    "SessionType" character varying(30) NOT NULL,
    "IsActive" boolean NOT NULL DEFAULT false,
    "WorkingDays" character varying(30) NOT NULL,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "RowVersion" bigint NOT NULL DEFAULT 0,
    CONSTRAINT "PK_timetable_schedule_profiles" PRIMARY KEY ("Id")
);

ALTER TABLE academics.timetable_schedule_profiles OWNER TO school_owner;

CREATE UNIQUE INDEX IF NOT EXISTS "IX_timetable_schedule_profiles_TenantId_Name"
    ON academics.timetable_schedule_profiles ("TenantId", "Name");

ALTER TABLE academics.timetable_schedule_profiles ENABLE ROW LEVEL SECURITY;
ALTER TABLE academics.timetable_schedule_profiles FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON academics.timetable_schedule_profiles;
CREATE POLICY tenant_isolation ON academics.timetable_schedule_profiles
    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid);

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

ALTER TABLE academics.timetable_period_configs OWNER TO school_owner;

GRANT SELECT, INSERT, UPDATE, DELETE
    ON academics.timetable_schedule_profiles, academics.timetable_period_configs
    TO school_app, school_admin_bypass;
