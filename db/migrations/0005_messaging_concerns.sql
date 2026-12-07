-- ==============================================================================
-- 0005_messaging_concerns.sql
-- Adds parent-to-school concern tickets and threaded messages with RLS.
-- ==============================================================================

CREATE TABLE IF NOT EXISTS messaging.concerns (
    "Id" uuid NOT NULL,
    "TenantId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "TicketNumber" character varying(24) NOT NULL,
    "SubmittedByUserId" uuid NOT NULL,
    "StudentId" uuid,
    "SectionId" uuid,
    "RecipientType" integer NOT NULL,
    "AssignedStaffUserId" uuid,
    "Category" integer NOT NULL,
    "Priority" integer NOT NULL,
    "Status" integer NOT NULL,
    "Subject" character varying(160) NOT NULL,
    "Description" character varying(2000) NOT NULL,
    "IsAnonymous" boolean NOT NULL DEFAULT false,
    "IsEscalated" boolean NOT NULL DEFAULT false,
    "EscalatedAt" timestamp with time zone,
    "EscalationReason" character varying(500),
    "CallbackRequested" boolean NOT NULL DEFAULT false,
    "CallbackMode" integer,
    "PreferredCallbackSlot" character varying(64),
    "CallbackScheduledAt" timestamp with time zone,
    "CallbackNotes" character varying(300),
    "AttachmentUrls" jsonb NOT NULL DEFAULT '[]'::jsonb,
    "FirstStaffReplyAt" timestamp with time zone,
    "ResolvedAt" timestamp with time zone,
    "ClosedAt" timestamp with time zone,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "CreatedBy" uuid,
    CONSTRAINT "PK_concerns" PRIMARY KEY ("Id")
);

ALTER TABLE messaging.concerns OWNER TO school_owner;

CREATE UNIQUE INDEX IF NOT EXISTS "IX_concerns_TenantId_OperationId"
    ON messaging.concerns ("TenantId", "OperationId");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_concerns_TenantId_TicketNumber"
    ON messaging.concerns ("TenantId", "TicketNumber");
CREATE INDEX IF NOT EXISTS "IX_concerns_TenantId_SubmittedByUserId_CreatedAt"
    ON messaging.concerns ("TenantId", "SubmittedByUserId", "CreatedAt" DESC);
CREATE INDEX IF NOT EXISTS "IX_concerns_TenantId_Status_AssignedStaffUserId"
    ON messaging.concerns ("TenantId", "Status", "AssignedStaffUserId");

ALTER TABLE messaging.concerns ENABLE ROW LEVEL SECURITY;
ALTER TABLE messaging.concerns FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON messaging.concerns;
CREATE POLICY tenant_isolation ON messaging.concerns
    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid);

GRANT SELECT, INSERT, UPDATE, DELETE ON messaging.concerns TO school_app, school_admin_bypass;

CREATE TABLE IF NOT EXISTS messaging.concern_messages (
    "Id" uuid NOT NULL,
    "TenantId" uuid NOT NULL,
    "ConcernId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "SenderUserId" uuid NOT NULL,
    "SenderRole" character varying(32) NOT NULL,
    "SenderDisplayName" character varying(120) NOT NULL,
    "Body" character varying(2000) NOT NULL,
    "AttachmentUrls" jsonb NOT NULL DEFAULT '[]'::jsonb,
    "IsInternalNote" boolean NOT NULL DEFAULT false,
    "IsSystemEvent" boolean NOT NULL DEFAULT false,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "CreatedBy" uuid,
    CONSTRAINT "PK_concern_messages" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_concern_messages_concerns_ConcernId"
        FOREIGN KEY ("ConcernId") REFERENCES messaging.concerns ("Id") ON DELETE CASCADE
);

ALTER TABLE messaging.concern_messages OWNER TO school_owner;

CREATE UNIQUE INDEX IF NOT EXISTS "IX_concern_messages_TenantId_OperationId"
    ON messaging.concern_messages ("TenantId", "OperationId");
CREATE INDEX IF NOT EXISTS "IX_concern_messages_TenantId_ConcernId_CreatedAt"
    ON messaging.concern_messages ("TenantId", "ConcernId", "CreatedAt");

ALTER TABLE messaging.concern_messages ENABLE ROW LEVEL SECURITY;
ALTER TABLE messaging.concern_messages FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_isolation ON messaging.concern_messages;
CREATE POLICY tenant_isolation ON messaging.concern_messages
    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid);

GRANT SELECT, INSERT, UPDATE, DELETE ON messaging.concern_messages TO school_app, school_admin_bypass;
