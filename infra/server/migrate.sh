#!/bin/sh
set -eu

: "${DB_OWNER_PASSWORD:?DB_OWNER_PASSWORD is required}"
export PGPASSWORD="$DB_OWNER_PASSWORD"

psql -v ON_ERROR_STOP=1 -h postgres -U school_owner -d vidyalaya_prod \
  -c 'CREATE TABLE IF NOT EXISTS platform.schema_migrations (name text PRIMARY KEY, applied_at timestamptz NOT NULL DEFAULT now())'

history_count=$(psql -v ON_ERROR_STOP=1 -At -h postgres -U school_owner -d vidyalaya_prod \
  -c 'SELECT COUNT(*) FROM platform.schema_migrations')
has_existing_schema=$(psql -v ON_ERROR_STOP=1 -At -h postgres -U school_owner -d vidyalaya_prod \
  -c "SELECT to_regclass('identity.users') IS NOT NULL AND to_regclass('identity.device_tokens') IS NOT NULL AND to_regclass('tenancy.schools') IS NOT NULL AND to_regclass('messaging.notifications') IS NOT NULL AND to_regclass('fees.cash_counter_sessions') IS NOT NULL AND to_regclass('attendance.school_events') IS NOT NULL")

if [ "$history_count" = "0" ] && [ "$has_existing_schema" = "t" ]; then
  echo "Existing Vidyalaya schema detected; recording historical migrations before applying new migrations"
  psql -v ON_ERROR_STOP=1 -h postgres -U school_owner -d vidyalaya_prod -c "
    INSERT INTO platform.schema_migrations (name) VALUES
      ('0001_fees_schema.sql'),
      ('0002_baseline_schema.sql'),
      ('0003_rls_and_index_hardening.sql'),
      ('0004_notifications_and_device_tokens.sql'),
      ('0005_fees_counter_and_late_fees.sql'),
      ('0006_school_events.sql')
    ON CONFLICT (name) DO NOTHING"
fi

for migration in /migrations/000[1-7]_*.sql; do
  name=$(basename "$migration")
  applied=$(psql -v ON_ERROR_STOP=1 -At -h postgres -U school_owner -d vidyalaya_prod \
    -c "SELECT EXISTS (SELECT 1 FROM platform.schema_migrations WHERE name = '$name')")

  if [ "$applied" = "t" ]; then
    echo "Skipping applied migration $name"
    continue
  fi

  echo "Applying migration $name"
  psql -v ON_ERROR_STOP=1 -h postgres -U school_owner -d vidyalaya_prod -f "$migration"
  psql -v ON_ERROR_STOP=1 -h postgres -U school_owner -d vidyalaya_prod \
    -c "INSERT INTO platform.schema_migrations (name) VALUES ('$name')"
done
