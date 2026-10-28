# Runbook: Database Backup and Disaster Restore

## Backup Policy
- Automated continuous 7-day point-in-time restore (PITR) via Azure PostgreSQL Flexible Server.
- Nightly logical `pg_dump` export written to encrypted Azure Blob storage in `centralindia`.

## Restore Procedure
1. **Point-In-Time Restore**:
   - In Azure Portal or via Azure CLI:
     ```bash
     az postgres flexible-server restore \
       --resource-group rg-vidyalaya-prod \
       --name psql-vidyalaya-prod-restored \
       --source-server psql-vidyalaya-prod \
       --restore-time "2026-10-28T12:00:00Z"
     ```
2. **Verify Integrity**:
   - Run verification query using `school_admin_bypass` to confirm table counts and schema validity.
3. **Switch Traffic**:
   - Update Key Vault connection string reference `ConnectionStrings__Default` to point to the restored server instance.
   - Restart Container App revisions.
