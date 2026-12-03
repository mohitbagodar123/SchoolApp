-- ==============================================================================
-- 0005_fees_counter_and_late_fees.sql
-- Adds late-fee policy columns on fees.fee_structures, cash counter shift
-- reconciliation (fees.cash_counter_sessions), and append-only advance fee
-- credit ledger (fees.student_fee_credit_entries) with FORCE ROW LEVEL SECURITY.
-- ==============================================================================

ALTER TABLE fees.fee_structures
    ADD COLUMN IF NOT EXISTS "LateFeeGraceDays" integer NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS "LateFeeFlatAmount" numeric(10,2) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS "LateFeePerDayAmount" numeric(10,2) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS "LateFeeMaxAmount" numeric(10,2) NULL;

CREATE TABLE IF NOT EXISTS fees.cash_counter_sessions (
    "Id" uuid NOT NULL,
    "OpenedByUserId" uuid NOT NULL,
    "OpenedByName" character varying(150) NOT NULL,
    "OpenedAt" timestamp with time zone NOT NULL,
    "OpeningCashAmount" numeric(12,2) NOT NULL DEFAULT 0,
    "ClosedByUserId" uuid NULL,
    "ClosedAt" timestamp with time zone NULL,
    "DeclaredCashAmount" numeric(12,2) NULL,
    "ExpectedCashAmount" numeric(12,2) NOT NULL DEFAULT 0,
    "ExpectedUpiAmount" numeric(12,2) NOT NULL DEFAULT 0,
    "ExpectedCardAmount" numeric(12,2) NOT NULL DEFAULT 0,
    "ExpectedChequeAmount" numeric(12,2) NOT NULL DEFAULT 0,
    "ExpectedNetBankingAmount" numeric(12,2) NOT NULL DEFAULT 0,
    "VarianceAmount" numeric(12,2) NULL,
    "Status" character varying(20) NOT NULL,
    "Notes" character varying(500) NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "CreatedBy" uuid NULL,
    "RowVersion" bigint NOT NULL DEFAULT 0,
    "TenantId" uuid NOT NULL,
    CONSTRAINT "PK_cash_counter_sessions" PRIMARY KEY ("Id")
);

CREATE INDEX IF NOT EXISTS "IX_cash_counter_sessions_TenantId_OpenedByUserId_Status"
    ON fees.cash_counter_sessions ("TenantId", "OpenedByUserId", "Status");

CREATE INDEX IF NOT EXISTS "IX_cash_counter_sessions_TenantId_OpenedAt"
    ON fees.cash_counter_sessions ("TenantId", "OpenedAt");

CREATE TABLE IF NOT EXISTS fees.student_fee_credit_entries (
    "Id" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "StudentName" character varying(150) NOT NULL,
    "AdmissionNumber" character varying(50) NOT NULL,
    "EntryType" character varying(30) NOT NULL,
    "Amount" numeric(12,2) NOT NULL,
    "Method" character varying(30) NOT NULL,
    "ReceiptNumber" character varying(64) NOT NULL,
    "ReferenceNo" character varying(128) NULL,
    "FeeInvoiceId" uuid NULL,
    "CollectedByUserId" uuid NOT NULL,
    "Notes" character varying(500) NULL,
    "OccurredAt" timestamp with time zone NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "CreatedBy" uuid NULL,
    "RowVersion" bigint NOT NULL DEFAULT 0,
    "TenantId" uuid NOT NULL,
    CONSTRAINT "PK_student_fee_credit_entries" PRIMARY KEY ("Id")
);

CREATE INDEX IF NOT EXISTS "IX_student_fee_credit_entries_TenantId_StudentId_OccurredAt"
    ON fees.student_fee_credit_entries ("TenantId", "StudentId", "OccurredAt");

GRANT SELECT, INSERT, UPDATE, DELETE ON fees.cash_counter_sessions TO school_app, school_admin_bypass;
GRANT SELECT, INSERT, UPDATE, DELETE ON fees.student_fee_credit_entries TO school_app, school_admin_bypass;

ALTER TABLE fees.cash_counter_sessions ENABLE ROW LEVEL SECURITY;
ALTER TABLE fees.cash_counter_sessions FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON fees.cash_counter_sessions;
CREATE POLICY tenant_isolation ON fees.cash_counter_sessions
    USING ("TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid);

ALTER TABLE fees.student_fee_credit_entries ENABLE ROW LEVEL SECURITY;
ALTER TABLE fees.student_fee_credit_entries FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON fees.student_fee_credit_entries;
CREATE POLICY tenant_isolation ON fees.student_fee_credit_entries
    USING ("TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid);
