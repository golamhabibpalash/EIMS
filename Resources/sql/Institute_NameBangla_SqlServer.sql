-- ============================================================================
-- Institute: name in Bangla - SQL SERVER
-- ----------------------------------------------------------------------------
-- Adds the optional [Institute].[NameBangla] column: shown at the top of every
-- page to users who chose Bangla (null = the English Name is shown).
-- Auto-applied on boot by SchemaBootstrapper (and by `platform apply-schema`).
-- Idempotent (safe to re-run). Single batch, no GO.
-- ============================================================================

IF COL_LENGTH(N'dbo.Institute', N'NameBangla') IS NULL
    ALTER TABLE [dbo].[Institute] ADD [NameBangla] nvarchar(300) NULL;
