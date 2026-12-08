#!/bin/sh
set -eu

: "${DB_OWNER_PASSWORD:?DB_OWNER_PASSWORD is required}"
export PGPASSWORD="$DB_OWNER_PASSWORD"

migration=/migrations/0001_initial_schema.sql
name=$(basename "$migration")

psql -v ON_ERROR_STOP=1 -h postgres -U school_owner -d vidyalaya_prod \
  -c 'CREATE TABLE IF NOT EXISTS platform.schema_migrations (name text PRIMARY KEY, applied_at timestamptz NOT NULL DEFAULT now())'

applied=$(psql -v ON_ERROR_STOP=1 -At -h postgres -U school_owner -d vidyalaya_prod \
  -c "SELECT EXISTS (SELECT 1 FROM platform.schema_migrations WHERE name = '$name')")

if [ "$applied" = "t" ]; then
  echo "Initial schema $name is already recorded"
else
  has_existing_schema=$(psql -v ON_ERROR_STOP=1 -At -h postgres -U school_owner -d vidyalaya_prod \
    -c "SELECT to_regclass('identity.users') IS NOT NULL AND to_regclass('tenancy.schools') IS NOT NULL AND to_regclass('messaging.notifications') IS NOT NULL AND to_regclass('records.students') IS NOT NULL AND to_regclass('attendance.attendance_entries') IS NOT NULL AND to_regclass('academics.exams') IS NOT NULL AND to_regclass('fees.fee_structures') IS NOT NULL AND to_regclass('platform.outbox') IS NOT NULL")

  if [ "$has_existing_schema" = "t" ]; then
    echo "Existing Vidyalaya schema detected; recording the initial schema as present"
    psql -v ON_ERROR_STOP=1 -h postgres -U school_owner -d vidyalaya_prod \
      -c "INSERT INTO platform.schema_migrations (name) VALUES ('$name') ON CONFLICT (name) DO NOTHING"
  fi
fi

for migration in /migrations/[0-9][0-9][0-9][0-9]_*.sql; do
  name=$(basename "$migration")
  case "$name" in
    0000_*)
      echo "Skipping bootstrap script $name"
      continue
      ;;
  esac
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
