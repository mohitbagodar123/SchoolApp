-- ==============================================================================
-- 0003_rls_and_index_hardening.sql
-- Idempotent PostgreSQL RLS, permissions, concurrency, and index hardening
-- ==============================================================================

-- 1. Ensure payroll schema & grants exist
CREATE SCHEMA IF NOT EXISTS payroll AUTHORIZATION school_owner;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

GRANT USAGE ON SCHEMA platform, identity, tenancy, records, attendance, academics, messaging, audit, dashboard, fees, payroll TO school_app, school_admin_bypass;
GRANT CREATE ON SCHEMA payroll TO school_owner;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA platform, identity, tenancy, records, attendance, academics, messaging, audit, dashboard, fees, payroll TO school_app, school_admin_bypass;
GRANT USAGE, SELECT, UPDATE ON ALL SEQUENCES IN SCHEMA platform, identity, tenancy, records, attendance, academics, messaging, audit, dashboard, fees, payroll TO school_app, school_admin_bypass;
ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA payroll
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO school_app, school_admin_bypass;
ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA payroll
  GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO school_app, school_admin_bypass;

-- 2. Harden platform.apply_tenant_rls (search_path, nullif, PascalCase + snake_case)
CREATE OR REPLACE FUNCTION platform.apply_tenant_rls(table_name text)
RETURNS void
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog, public
AS $$
DECLARE
  resolved_table regclass;
  tenant_col text;
BEGIN
  resolved_table := table_name::regclass;

  SELECT a.attname INTO tenant_col
  FROM pg_catalog.pg_attribute a
  WHERE a.attrelid = resolved_table
    AND a.attnum > 0
    AND NOT a.attisdropped
    AND a.attname IN ('TenantId', 'tenant_id')
  ORDER BY CASE a.attname WHEN 'TenantId' THEN 0 ELSE 1 END
  LIMIT 1;

  IF tenant_col IS NULL THEN
    RAISE EXCEPTION 'Table % does not have a TenantId or tenant_id column.', resolved_table;
  END IF;

  EXECUTE format('ALTER TABLE %s ENABLE ROW LEVEL SECURITY', resolved_table);
  EXECUTE format('ALTER TABLE %s FORCE ROW LEVEL SECURITY', resolved_table);
  EXECUTE format('DROP POLICY IF EXISTS tenant_isolation ON %s', resolved_table);
  EXECUTE format(
    'CREATE POLICY tenant_isolation ON %s ' ||
    '  USING (%I = nullif(current_setting(''app.tenant_id'', true), '''')::uuid) ' ||
    '  WITH CHECK (%I = nullif(current_setting(''app.tenant_id'', true), '''')::uuid)',
    resolved_table, tenant_col, tenant_col
  );
END;
$$;

REVOKE ALL ON FUNCTION platform.apply_tenant_rls(text) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION platform.apply_tenant_rls(text) TO school_owner;

-- 3. Apply FORCE ROW LEVEL SECURITY across all tenant-owned tables (including 5 attendance tables)
DO $$
DECLARE r record;
BEGIN
  FOR r IN
    SELECT c.table_schema, c.table_name
    FROM information_schema.columns c
    JOIN information_schema.tables t
      ON t.table_schema = c.table_schema AND t.table_name = c.table_name
    WHERE c.column_name IN ('TenantId', 'tenant_id')
      AND t.table_type = 'BASE TABLE'
      AND c.table_schema IN ('tenancy', 'records', 'attendance', 'academics', 'messaging', 'audit', 'dashboard', 'fees', 'payroll')
  LOOP
    PERFORM platform.apply_tenant_rls(quote_ident(r.table_schema) || '.' || quote_ident(r.table_name));
  END LOOP;
END $$;

-- 4. Parent-join RLS policies for child tables without TenantId
DO $$
BEGIN
  IF to_regclass('academics.grade_bands') IS NOT NULL THEN
    ALTER TABLE academics.grade_bands ENABLE ROW LEVEL SECURITY;
    ALTER TABLE academics.grade_bands FORCE ROW LEVEL SECURITY;
    DROP POLICY IF EXISTS tenant_isolation ON academics.grade_bands;
    CREATE POLICY tenant_isolation ON academics.grade_bands
      USING (EXISTS (
        SELECT 1 FROM academics.grade_scales gs
        WHERE gs."Id" = "GradeScaleId"
          AND gs."TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid
      ))
      WITH CHECK (EXISTS (
        SELECT 1 FROM academics.grade_scales gs
        WHERE gs."Id" = "GradeScaleId"
          AND gs."TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid
      ));
  END IF;

  IF to_regclass('fees.fee_invoice_line_items') IS NOT NULL THEN
    ALTER TABLE fees.fee_invoice_line_items ENABLE ROW LEVEL SECURITY;
    ALTER TABLE fees.fee_invoice_line_items FORCE ROW LEVEL SECURITY;
    DROP POLICY IF EXISTS tenant_isolation ON fees.fee_invoice_line_items;
    CREATE POLICY tenant_isolation ON fees.fee_invoice_line_items
      USING (EXISTS (
        SELECT 1 FROM fees.fee_invoices fi
        WHERE fi."Id" = "FeeInvoiceId"
          AND fi."TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid
      ))
      WITH CHECK (EXISTS (
        SELECT 1 FROM fees.fee_invoices fi
        WHERE fi."Id" = "FeeInvoiceId"
          AND fi."TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid
      ));
  END IF;

  IF to_regclass('fees.fee_structure_items') IS NOT NULL THEN
    ALTER TABLE fees.fee_structure_items ENABLE ROW LEVEL SECURITY;
    ALTER TABLE fees.fee_structure_items FORCE ROW LEVEL SECURITY;
    DROP POLICY IF EXISTS tenant_isolation ON fees.fee_structure_items;
    CREATE POLICY tenant_isolation ON fees.fee_structure_items
      USING (EXISTS (
        SELECT 1 FROM fees.fee_structures fs
        WHERE fs."Id" = "FeeStructureId"
          AND fs."TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid
      ))
      WITH CHECK (EXISTS (
        SELECT 1 FROM fees.fee_structures fs
        WHERE fs."Id" = "FeeStructureId"
          AND fs."TenantId" = nullif(current_setting('app.tenant_id', true), '')::uuid
      ));
  END IF;
END $$;

-- 5. Append-only immutability on school fact audit/version tables
DO $$
BEGIN
  IF to_regclass('attendance.attendance_audits') IS NOT NULL THEN
    REVOKE UPDATE, DELETE ON attendance.attendance_audits FROM school_app;
  END IF;
  IF to_regclass('academics.mark_entry_versions') IS NOT NULL THEN
    REVOKE UPDATE, DELETE ON academics.mark_entry_versions FROM school_app;
  END IF;
END $$;

-- 6. Missing TenantId-leading composite indexes & partial outbox index
DO $$
BEGIN
  IF to_regclass('tenancy.import_jobs') IS NOT NULL THEN
    CREATE INDEX IF NOT EXISTS "IX_import_jobs_TenantId_Status_CreatedAt"
      ON tenancy.import_jobs ("TenantId", "Status", "CreatedAt" DESC);
  END IF;

  IF to_regclass('tenancy.academic_terms') IS NOT NULL THEN
    CREATE INDEX IF NOT EXISTS "IX_academic_terms_TenantId_AcademicYearId"
      ON tenancy.academic_terms ("TenantId", "AcademicYearId");
  END IF;

  IF to_regclass('tenancy.import_row_errors') IS NOT NULL THEN
    CREATE INDEX IF NOT EXISTS "IX_import_row_errors_TenantId_ImportJobId"
      ON tenancy.import_row_errors ("TenantId", "ImportJobId");
  END IF;

  IF to_regclass('attendance.staff_attendance_override_requests') IS NOT NULL THEN
    CREATE INDEX IF NOT EXISTS "IX_staff_attendance_override_requests_TenantId_StaffId_Date"
      ON attendance.staff_attendance_override_requests ("TenantId", "StaffId", "Date");
    CREATE INDEX IF NOT EXISTS "IX_staff_attendance_override_requests_TenantId_Status"
      ON attendance.staff_attendance_override_requests ("TenantId", "Status");
  END IF;

  IF to_regclass('attendance.staff_leave_requests') IS NOT NULL THEN
    CREATE INDEX IF NOT EXISTS "IX_staff_leave_requests_TenantId_StaffId_StartDate_EndDate"
      ON attendance.staff_leave_requests ("TenantId", "StaffId", "StartDate", "EndDate");
    CREATE INDEX IF NOT EXISTS "IX_staff_leave_requests_TenantId_Status"
      ON attendance.staff_leave_requests ("TenantId", "Status");
  END IF;

  IF to_regclass('platform.outbox') IS NOT NULL THEN
    DROP INDEX IF EXISTS platform.ix_platform_outbox_unprocessed;
    CREATE INDEX IF NOT EXISTS ix_platform_outbox_unprocessed
      ON platform.outbox ("Queue", "CreatedAt")
      WHERE "ProcessedAt" IS NULL;
  END IF;
END $$;

-- 7. Drop unused bigint "RowVersion" columns so Npgsql maps Entity.RowVersion to PostgreSQL xmin
DO $$
DECLARE r record;
BEGIN
  FOR r IN
    SELECT c.table_schema, c.table_name
    FROM information_schema.columns c
    JOIN information_schema.tables t
      ON t.table_schema = c.table_schema AND t.table_name = c.table_name
    WHERE c.column_name = 'RowVersion'
      AND c.data_type = 'bigint'
      AND t.table_type = 'BASE TABLE'
      AND c.table_schema IN ('identity', 'tenancy', 'records', 'attendance', 'academics', 'messaging', 'audit', 'dashboard', 'fees', 'payroll')
  LOOP
    EXECUTE format('ALTER TABLE %I.%I DROP COLUMN IF EXISTS "RowVersion"', r.table_schema, r.table_name);
  END LOOP;
END $$;
