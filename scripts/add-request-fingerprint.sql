-- Additive upgrade for an existing PostgreSQL database; no rows are rewritten or removed.
-- New databases created from the EF model already contain this nullable column.
ALTER TABLE "IdempotencyRecords"
    ADD COLUMN IF NOT EXISTS "RequestFingerprint" character varying(64);
-- Existing NULL fingerprints deliberately reject automatic replay and require reconciliation.
