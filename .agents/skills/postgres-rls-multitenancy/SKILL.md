---
name: postgres-rls-multitenancy
description: PostgreSQL Row-Level Security (RLS) standards, database roles, tenant isolation helper, and leak testing for Vidyalaya.
---

# PostgreSQL Row-Level Security & Multi-Tenancy

## 1. Database Roles

| Role | Permissions | Usage |
|---|---|---|
| `school_owner` | DDL, table owner | Schema migrations in CI/CD pipeline |
| `school_app` | DML (SELECT, INSERT, UPDATE, DELETE), no BYPASSRLS | Runtime role for API and background Worker |
| `school_admin_bypass` | DML + BYPASSRLS | Platform SuperAdmin & Outbox poller (audited) |

## 2. RLS Policy Pattern

Every tenant-scoped table must apply Row-Level Security:
```sql
CREATE OR REPLACE FUNCTION platform.apply_tenant_rls(table_name text)
RETURNS void LANGUAGE plpgsql AS $$
BEGIN
  EXECUTE format('ALTER TABLE %s ENABLE ROW LEVEL SECURITY', table_name);
  EXECUTE format('ALTER TABLE %s FORCE ROW LEVEL SECURITY', table_name);
  EXECUTE format(
    'DROP POLICY IF EXISTS tenant_isolation ON %s; ' ||
    'CREATE POLICY tenant_isolation ON %s ' ||
    '  USING (tenant_id = nullif(current_setting(''app.tenant_id'', true), '''')::uuid) ' ||
    '  WITH CHECK (tenant_id = nullif(current_setting(''app.tenant_id'', true), '''')::uuid);',
    table_name, table_name
  );
END;
$$;
```

## 3. Transaction-Local Setting

In the application:
```sql
SELECT set_config('app.tenant_id', @tenant_id, true);
```
Setting `true` makes the variable transaction-local (equivalent to `SET LOCAL`). This guarantees connection pooling (e.g. PgBouncer) does not leak tenant contexts across requests.

If `app.tenant_id` is not set or empty, `current_setting('app.tenant_id', true)` evaluates to `NULL`, causing `tenant_id = NULL` to yield `UNKNOWN` (false), completely denying row visibility (fail-closed).

## 4. Leak Test Verification

Every new tenant table must be verified by `RlsLeakTests`:
1. Insert data for `Tenant A` and `Tenant B`.
2. Query with `app.tenant_id = Tenant A` -> assert only Tenant A data returned.
3. Query with no `app.tenant_id` -> assert 0 rows returned.
4. Attempt to write with mismatched `tenant_id` -> assert failure due to `WITH CHECK` constraint.
