-- ==============================================================================
-- 0009_fee_upi_verification.sql
-- Adds parent UTR submission & accountant verification tracking columns to
-- fees.fee_payments for direct school UPI verification.
-- ==============================================================================

ALTER TABLE fees.fee_payments ADD COLUMN IF NOT EXISTS "SubmittedAt" timestamp with time zone;
ALTER TABLE fees.fee_payments ADD COLUMN IF NOT EXISTS "VerifiedByUserId" uuid;
ALTER TABLE fees.fee_payments ADD COLUMN IF NOT EXISTS "VerifiedAt" timestamp with time zone;
ALTER TABLE fees.fee_payments ADD COLUMN IF NOT EXISTS "RejectionReason" character varying(500);

CREATE INDEX IF NOT EXISTS "IX_fee_payments_TenantId_Status"
    ON fees.fee_payments ("TenantId", "Status");
