CREATE TABLE IF NOT EXISTS records.certificate_issuances (
    "Id" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "StudentName" character varying(200) NOT NULL,
    "AdmissionNumber" character varying(50) NOT NULL,
    "Type" character varying(20) NOT NULL,
    "CertificateNumber" character varying(32) NOT NULL,
    "ClassName" character varying(120) NOT NULL,
    "Details" character varying(300) NOT NULL,
    "AcademicYear" character varying(20),
    "Language" character varying(2) NOT NULL,
    "IssuedAt" timestamp with time zone NOT NULL,
    "IssuedByUserId" uuid NOT NULL,
    "PdfBytes" bytea NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "CreatedBy" uuid,
    "TenantId" uuid NOT NULL,
    CONSTRAINT "PK_certificate_issuances" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_certificate_issuances_students_StudentId"
        FOREIGN KEY ("StudentId") REFERENCES records.students ("Id") ON DELETE RESTRICT
);

ALTER TABLE records.certificate_issuances
    ADD COLUMN IF NOT EXISTS "OperationId" uuid NOT NULL DEFAULT gen_random_uuid();
ALTER TABLE records.certificate_issuances ALTER COLUMN "OperationId" DROP DEFAULT;

ALTER TABLE records.certificate_issuances OWNER TO school_owner;
CREATE UNIQUE INDEX IF NOT EXISTS "IX_certificate_issuances_TenantId_CertificateNumber"
    ON records.certificate_issuances ("TenantId", "CertificateNumber");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_certificate_issuances_TenantId_OperationId"
    ON records.certificate_issuances ("TenantId", "OperationId");
CREATE INDEX IF NOT EXISTS "IX_certificate_issuances_TenantId_StudentId_IssuedAt"
    ON records.certificate_issuances ("TenantId", "StudentId", "IssuedAt");

ALTER TABLE records.certificate_issuances ENABLE ROW LEVEL SECURITY;
ALTER TABLE records.certificate_issuances FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON records.certificate_issuances;
CREATE POLICY tenant_isolation ON records.certificate_issuances
    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid);

GRANT SELECT, INSERT, UPDATE, DELETE ON records.certificate_issuances TO school_app, school_admin_bypass;
