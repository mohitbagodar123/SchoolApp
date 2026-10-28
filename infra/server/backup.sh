#!/usr/bin/env bash
# ==============================================================================
# Daily Automated Backup Script for Vidyalaya Local Server
# Backs up the PostgreSQL database to a timestamped compressed SQL archive
# ==============================================================================
set -euo pipefail

BACKUP_DIR="${HOME}/vidyalaya-backups"
TIMESTAMP=$(date +"%Y%m%d_%H%M%S")
BACKUP_FILE="${BACKUP_DIR}/vidyalaya_prod_${TIMESTAMP}.sql.gz"

mkdir -p "${BACKUP_DIR}"

echo "[$(date)] Starting Vidyalaya database backup..."

# Execute pg_dump inside the running postgres container
docker exec -t vidyalaya-postgres-prod pg_dump -U postgres -d vidyalaya_prod | gzip > "${BACKUP_FILE}"

echo "[$(date)] Backup successfully created at: ${BACKUP_FILE}"

# Retention: Delete backups older than 30 days
find "${BACKUP_DIR}" -type f -name "vidyalaya_prod_*.sql.gz" -mtime +30 -delete

echo "[$(date)] Old backups purged. Backup complete."
