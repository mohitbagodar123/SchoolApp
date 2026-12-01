-- ==============================================================================
-- 0001_fees_schema.sql
-- Dedicated PostgreSQL schema and grants for the Fees & UPI Payments module
-- ==============================================================================

CREATE SCHEMA IF NOT EXISTS fees AUTHORIZATION school_owner;
GRANT USAGE ON SCHEMA fees TO school_app, school_admin_bypass;
GRANT CREATE ON SCHEMA fees TO school_owner;

ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA fees
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO school_app, school_admin_bypass;

ALTER DEFAULT PRIVILEGES FOR ROLE school_owner IN SCHEMA fees
  GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO school_app, school_admin_bypass;
