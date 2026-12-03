-- 0004_notifications_and_device_tokens.sql
-- Adds persistent device tokens for push notifications and deep-link metadata on notifications.

CREATE TABLE IF NOT EXISTS identity.device_tokens (
    "Id" uuid NOT NULL,
    "TenantId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Token" character varying(512) NOT NULL,
    "Platform" character varying(32) NOT NULL,
    "DeviceName" character varying(128) NOT NULL,
    "IsActive" boolean NOT NULL DEFAULT true,
    "LastSeenAt" timestamp with time zone NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "CreatedBy" uuid,
    "RowVersion" bigint NOT NULL DEFAULT 0,
    CONSTRAINT "PK_device_tokens" PRIMARY KEY ("Id")
);

CREATE INDEX IF NOT EXISTS "IX_device_tokens_TenantId_UserId_IsActive"
    ON identity.device_tokens ("TenantId", "UserId", "IsActive");

CREATE UNIQUE INDEX IF NOT EXISTS "IX_device_tokens_TenantId_UserId_Token"
    ON identity.device_tokens ("TenantId", "UserId", "Token");

ALTER TABLE identity.device_tokens ENABLE ROW LEVEL SECURITY;
ALTER TABLE identity.device_tokens FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON identity.device_tokens;
CREATE POLICY tenant_isolation ON identity.device_tokens
    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid);

ALTER TABLE messaging.notifications
    ADD COLUMN IF NOT EXISTS "TargetRoute" character varying(256),
    ADD COLUMN IF NOT EXISTS "Metadata" text;

CREATE INDEX IF NOT EXISTS "IX_deliveries_TenantId_RecipientId_ReadAt_CreatedAt"
    ON messaging.deliveries ("TenantId", "RecipientId", "ReadAt", "CreatedAt" DESC);
