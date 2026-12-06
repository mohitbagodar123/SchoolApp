-- Adds the tenant-scoped school expense table used by DashboardDbContext.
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
    "IsVoided" boolean NOT NULL,
    "VoidedAt" timestamp with time zone,
    "VoidReason" character varying(300),
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "CreatedBy" uuid,
    "TenantId" uuid NOT NULL,
    CONSTRAINT "PK_school_expenses" PRIMARY KEY ("Id")
);

ALTER TABLE dashboard.school_expenses OWNER TO school_owner;
CREATE INDEX IF NOT EXISTS "IX_school_expenses_TenantId_ExpenseDate"
    ON dashboard.school_expenses ("TenantId", "ExpenseDate");
CREATE INDEX IF NOT EXISTS "IX_school_expenses_TenantId_Category"
    ON dashboard.school_expenses ("TenantId", "Category");

ALTER TABLE dashboard.school_expenses ENABLE ROW LEVEL SECURITY;
ALTER TABLE dashboard.school_expenses FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON dashboard.school_expenses;
CREATE POLICY tenant_isolation ON dashboard.school_expenses
    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid);

GRANT SELECT, INSERT, UPDATE, DELETE ON dashboard.school_expenses TO school_app, school_admin_bypass;
