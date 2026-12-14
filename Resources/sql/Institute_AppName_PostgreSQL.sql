-- ============================================================================
-- Institute: mobile app display name - POSTGRESQL
-- ----------------------------------------------------------------------------
-- Same change as Institute_AppName_SqlServer.sql. Auto-applied on boot by
-- SchemaBootstrapper and to every platform school by `platform apply-schema`.
-- Idempotent (safe to re-run).
-- ============================================================================

ALTER TABLE "Institute" ADD COLUMN IF NOT EXISTS "AppName" character varying(100) NULL;
