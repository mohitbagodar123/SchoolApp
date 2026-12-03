-- ==============================================================================
-- 0006_school_events.sql
-- Adds attendance.school_events for the unified School Events & Holiday Calendar.
-- ==============================================================================

CREATE TABLE IF NOT EXISTS attendance.school_events (
    "Id" uuid NOT NULL,
    "Title" character varying(150) NOT NULL,
    "Description" character varying(500) NULL,
    "StartDate" date NOT NULL,
    "EndDate" date NOT NULL,
    "Category" character varying(30) NOT NULL,
    "Audience" character varying(40) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "CreatedBy" uuid NULL,
    "RowVersion" bigint NOT NULL DEFAULT 0,
    "TenantId" uuid NOT NULL,
    CONSTRAINT "PK_school_events" PRIMARY KEY ("Id")
);

CREATE INDEX IF NOT EXISTS "IX_school_events_TenantId_StartDate_EndDate"
    ON attendance.school_events ("TenantId", "StartDate", "EndDate");

GRANT SELECT, INSERT, UPDATE, DELETE ON attendance.school_events TO school_app, school_admin_bypass;

ALTER TABLE attendance.school_events ENABLE ROW LEVEL SECURITY;
ALTER TABLE attendance.school_events FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON attendance.school_events;
CREATE POLICY tenant_isolation ON attendance.school_events
    USING ("TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid);
