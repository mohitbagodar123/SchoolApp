#!/bin/sh
set -eu

if [ "${ALLOW_DEV_DB_PASSWORDS:-false}" = "true" ]; then
  DB_OWNER_PASSWORD="${DB_OWNER_PASSWORD:-school_owner_dev}"
  DB_APP_PASSWORD="${DB_APP_PASSWORD:-school_app_dev}"
  DB_BYPASS_PASSWORD="${DB_BYPASS_PASSWORD:-school_bypass_dev}"
else
  : "${DB_OWNER_PASSWORD:?DB_OWNER_PASSWORD must be set in production}"
  : "${DB_APP_PASSWORD:?DB_APP_PASSWORD must be set in production}"
  : "${DB_BYPASS_PASSWORD:?DB_BYPASS_PASSWORD must be set in production}"
fi

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
  -v owner_pw="$DB_OWNER_PASSWORD" \
  -v app_pw="$DB_APP_PASSWORD" \
  -v bypass_pw="$DB_BYPASS_PASSWORD" <<'EOSQL'
SELECT set_config('init.owner_pw', :'owner_pw', false);
SELECT set_config('init.app_pw', :'app_pw', false);
SELECT set_config('init.bypass_pw', :'bypass_pw', false);
DO $$
BEGIN
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'school_owner') THEN
    EXECUTE format('CREATE ROLE school_owner WITH LOGIN PASSWORD %L', current_setting('init.owner_pw'));
  END IF;
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'school_app') THEN
    EXECUTE format('CREATE ROLE school_app WITH LOGIN PASSWORD %L NOBYPASSRLS', current_setting('init.app_pw'));
  END IF;
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'school_admin_bypass') THEN
    EXECUTE format('CREATE ROLE school_admin_bypass WITH LOGIN PASSWORD %L BYPASSRLS', current_setting('init.bypass_pw'));
  END IF;
END $$;
EOSQL
