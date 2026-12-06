#!/usr/bin/env bash
# ==============================================================================
# Daily Automated Backup Script for Vidyalaya Local Server
# Backs up PostgreSQL and persistent uploaded files to timestamped archives.
# ==============================================================================
set -euo pipefail

BACKUP_DIR="${HOME}/vidyalaya-backups"
TIMESTAMP=$(date +"%Y%m%d_%H%M%S")
DB_BACKUP_FILE="${BACKUP_DIR}/vidyalaya_prod_${TIMESTAMP}.dump"
UPLOADS_BACKUP_FILE="${BACKUP_DIR}/vidyalaya_uploads_${TIMESTAMP}.tar.gz"

mkdir -p "${BACKUP_DIR}"

echo "[$(date)] Starting Vidyalaya database backup..."

docker exec vidyalaya-postgres-prod pg_dump -U postgres -d vidyalaya_prod -Fc > "${DB_BACKUP_FILE}"
docker exec vidyalaya-api tar -C /var/lib/vidyalaya -czf - uploads > "${UPLOADS_BACKUP_FILE}"

test -s "${DB_BACKUP_FILE}"
test -s "${UPLOADS_BACKUP_FILE}"
echo "[$(date)] Database backup created at: ${DB_BACKUP_FILE}"
echo "[$(date)] Upload backup created at: ${UPLOADS_BACKUP_FILE}"

# Retention: Delete backups older than 30 days
find "${BACKUP_DIR}" -type f \( -name "vidyalaya_prod_*.dump" -o -name "vidyalaya_uploads_*.tar.gz" \) -mtime +30 -delete

echo "[$(date)] Old backups purged. Backup complete."
