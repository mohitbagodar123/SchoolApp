-- ==============================================================================
-- 0004_digital_signatures.sql
-- Adds digital signature columns to tenancy.school_settings and records.staff.
-- ==============================================================================

ALTER TABLE tenancy.school_settings
    ADD COLUMN IF NOT EXISTS "PrincipalSignaturePath" text,
    ADD COLUMN IF NOT EXISTS "PrincipalSignatoryName" text,
    ADD COLUMN IF NOT EXISTS "SchoolSealPath" text,
    ADD COLUMN IF NOT EXISTS "ExamControllerSignaturePath" text,
    ADD COLUMN IF NOT EXISTS "ExamControllerName" text,
    ADD COLUMN IF NOT EXISTS "AuthorizedSignatoryPath" text,
    ADD COLUMN IF NOT EXISTS "AuthorizedSignatoryName" text;

ALTER TABLE records.staff
    ADD COLUMN IF NOT EXISTS "SignaturePath" text;
