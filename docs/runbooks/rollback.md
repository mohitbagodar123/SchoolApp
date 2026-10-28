# Runbook: Emergency Rollback

## When to Rollback
- Critical production bug affecting attendance recording or parent notification delivery.
- Health check failure or repeated container crashes.

## Rollback Procedure
1. **Container Reversion**:
   - Revert Azure Container Apps active revision to the previous stable revision.
   - Traffic switches instantaneously with 0 downtime.
2. **Database Schema Considerations**:
   - Vidyalaya adheres to the **Expand / Contract** pattern. Database migrations never introduce breaking backward-incompatible column drops in the same release.
   - The previous application container version will continue to operate safely against the expanded database schema.
3. **Verify Health**:
   - Confirm healthy status on `GET /api/v1/health`.
   - Notify on-call team and review logs in Application Insights / Log Analytics.
