-- Remove the retired SMS delivery and OTP login feature.
-- The historical baseline is intentionally unchanged; this migration makes
-- fresh and existing databases converge on the current application schema.
BEGIN;

DROP TABLE IF EXISTS messaging.sms_ledgers;
DROP TABLE IF EXISTS identity.otp_challenges;

ALTER TABLE IF EXISTS messaging.message_templates
    DROP COLUMN IF EXISTS "DltTemplateId",
    DROP COLUMN IF EXISTS "DltPrincipalEntityId",
    DROP COLUMN IF EXISTS "DltHeaderId";

ALTER TABLE IF EXISTS tenancy.schools
    DROP COLUMN IF EXISTS "SmsMonthlyCap",
    DROP COLUMN IF EXISTS "SmsUsedThisMonth";

ALTER TABLE IF EXISTS tenancy.school_settings
    DROP COLUMN IF EXISTS "SmsFallbackEnabled";

COMMIT;
