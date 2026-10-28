# Runbook: Staging & Production Deployment

## Prerequisites
- Azure CLI authenticated with subscription permissions for Central India resource group.
- Container image tagged with git commit SHA in GitHub Packages or Azure Container Registry.

## Deployment Steps
1. **Database Migrations (`school_owner`)**:
   - Run EF Core and SQL migrations using the migration runner container or pipeline task with `school_owner` credentials.
   - Verify all migrations apply successfully and update `__ef_migrations`.
2. **Container Update**:
   - Deploy image revision to Container Apps:
     - `api`: Update image tag.
     - `worker`: Update image tag.
3. **Health Check Verification**:
   - Query `GET https://<api-fqdn>/api/v1/health`.
   - Confirm status returns `200 OK` with `"status": "Healthy"`.
