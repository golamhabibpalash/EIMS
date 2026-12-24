-- ============================================================================
-- Institute: name in Bangla - POSTGRESQL
-- ----------------------------------------------------------------------------
-- Same change as Institute_NameBangla_SqlServer.sql. Auto-applied on boot by
-- SchemaBootstrapper and to every platform school by `platform apply-schema`.
-- Idempotent (safe to re-run).
-- ============================================================================

ALTER TABLE "Institute" ADD COLUMN IF NOT EXISTS "NameBangla" character varying(300) NULL;
