-- ==============================================================================
-- 0000_roles_and_rls_helpers.sql
-- Base roles, schemas, extensions, and RLS helper functions for Vidyalaya
-- ==============================================================================

-- 1. Extensions
CREATE EXTENSION IF NOT EXISTS "citext";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- 2. Database Roles
DO $$
BEGIN
  -- DDL Owner Role (Runs migrations)
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'school_owner') THEN
    CREATE ROLE school_owner WITH LOGIN PASSWORD 'school_owner_dev';
  END IF;

  -- Application Runtime Role (API & Worker, DML only, NO BYPASSRLS)
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'school_app') THEN
    CREATE ROLE school_app WITH LOGIN PASSWORD 'school_app_dev' NOBYPASSRLS;
  END IF;

  -- System Scope Bypass Role (Outbox poller, SuperAdmin platform scripts)
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'school_admin_bypass') THEN
    CREATE ROLE school_admin_bypass WITH LOGIN PASSWORD 'school_bypass_dev' BYPASSRLS;
  END IF;
END $$;

-- 3. Schemas per Module
CREATE SCHEMA IF NOT EXISTS platform AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS identity AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS tenancy AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS records AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS attendance AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS academics AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS messaging AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS audit AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS dashboard AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS fees AUTHORIZATION school_owner;
CREATE SCHEMA IF NOT EXISTS payroll AUTHORIZATION school_owner;

-- 4. Schema Permissions
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

GRANT USAGE ON SCHEMA platform, identity, tenancy, records, attendance, academics, messaging, audit, dashboard, fees, payroll TO school_app, school_admin_bypass;
GRANT CREATE ON SCHEMA platform, identity, tenancy, records, attendance, academics, messaging, audit, dashboard, fees, payroll TO school_owner;

ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA platform, identity, tenancy, records, attendance, academics, messaging, audit, dashboard, fees, payroll
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO school_app, school_admin_bypass;

ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA platform, identity, tenancy, records, attendance, academics, messaging, audit, dashboard, fees, payroll
  GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO school_app, school_admin_bypass;

-- 5. RLS Helper Function (supports both PascalCase "TenantId" and snake_case tenant_id)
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

  -- Enable and force row level security
  EXECUTE format('ALTER TABLE %s ENABLE ROW LEVEL SECURITY', resolved_table);
  EXECUTE format('ALTER TABLE %s FORCE ROW LEVEL SECURITY', resolved_table);

  -- Drop existing policy if any, then recreate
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
ALTER FUNCTION platform.apply_tenant_rls(text) OWNER TO school_owner;

-- 6. Append-Only Immutability for Audit Schema
ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA audit
  REVOKE UPDATE, DELETE ON TABLES FROM school_app;
