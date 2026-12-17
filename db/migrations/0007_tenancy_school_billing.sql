-- ==============================================================================
-- 0007_tenancy_school_billing.sql
-- Adds school subscription/payment tracking columns to tenancy.schools,
-- creates tenancy.school_payments ledger for SuperAdmin billing history,
-- and indexes audit.audit_logs ("Action", "Timestamp" DESC) for login queries.
-- ==============================================================================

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
    "RowVersion" bigint NOT NULL DEFAULT 0,
    CONSTRAINT "PK_school_payments" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_school_payments_schools_SchoolId"
        FOREIGN KEY ("SchoolId") REFERENCES tenancy.schools ("Id") ON DELETE CASCADE
);

ALTER TABLE tenancy.school_payments OWNER TO school_owner;

CREATE INDEX IF NOT EXISTS "IX_school_payments_SchoolId_PaidOn"
    ON tenancy.school_payments ("SchoolId", "PaidOn" DESC);

GRANT SELECT, INSERT, UPDATE, DELETE
    ON tenancy.school_payments
    TO school_app, school_admin_bypass;

CREATE INDEX IF NOT EXISTS "IX_audit_logs_Action_Timestamp"
    ON audit.audit_logs ("Action", "Timestamp" DESC);
