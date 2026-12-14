-- ============================================================================
-- Institute: mobile app display name - SQL SERVER
-- ----------------------------------------------------------------------------
-- Adds the optional [Institute].[AppName] column: the name the SchoolBD mobile
-- app shows for this school (null = the app uses the institute Name).
-- Auto-applied on boot by SchemaBootstrapper (and by `platform apply-schema`).
-- Idempotent (safe to re-run). Single batch, no GO.
-- ============================================================================

IF COL_LENGTH(N'dbo.Institute', N'AppName') IS NULL
    ALTER TABLE [dbo].[Institute] ADD [AppName] nvarchar(100) NULL;
