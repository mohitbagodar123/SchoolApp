-- ==============================================================================
-- 0008_class_subjects_and_electives.sql
-- Adds per-class subject curriculum mapping (tenancy.class_subjects) and
-- per-student academic-year elective selections (records.student_electives)
-- with PostgreSQL Row-Level Security (RLS).
-- ==============================================================================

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

ALTER TABLE tenancy.class_subjects OWNER TO school_owner;

CREATE UNIQUE INDEX IF NOT EXISTS "IX_class_subjects_TenantId_ClassRoomId_SubjectId"
    ON tenancy.class_subjects ("TenantId", "ClassRoomId", "SubjectId");

ALTER TABLE tenancy.class_subjects ENABLE ROW LEVEL SECURITY;
ALTER TABLE tenancy.class_subjects FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON tenancy.class_subjects;
CREATE POLICY tenant_isolation ON tenancy.class_subjects
    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid);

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

ALTER TABLE records.student_electives OWNER TO school_owner;

CREATE UNIQUE INDEX IF NOT EXISTS "IX_student_electives_TenantId_StudentId_SubjectId_AcademicYearId"
    ON records.student_electives ("TenantId", "StudentId", "SubjectId", "AcademicYearId");

ALTER TABLE records.student_electives ENABLE ROW LEVEL SECURITY;
ALTER TABLE records.student_electives FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON records.student_electives;
CREATE POLICY tenant_isolation ON records.student_electives
    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid);

GRANT SELECT, INSERT, UPDATE, DELETE
    ON records.student_electives
    TO school_app, school_admin_bypass;

ALTER TABLE IF EXISTS tenancy.class_subjects
    ADD COLUMN IF NOT EXISTS "CreatedBy" uuid;

ALTER TABLE IF EXISTS records.student_electives
    ADD COLUMN IF NOT EXISTS "CreatedBy" uuid;
