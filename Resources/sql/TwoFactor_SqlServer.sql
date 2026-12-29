-- ============================================================================
-- Two-Step Sign-in - SQL SERVER (schema; same content as the PostgreSQL script)
-- Creates TwoFactorSettings (one row) and seeds it SWITCHED OFF. Edited in
-- Admin > Security Setup > Two-Step Sign-in. Each user's authenticator key and recovery codes are
-- Identity's own rows in AspNetUserTokens (no new table). Permission: TwoFactor_Claims_SqlServer.sql.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Auto-applied on boot by SchemaBootstrapper.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'[TwoFactorSettings]', N'U') IS NULL
CREATE TABLE [TwoFactorSettings] (
    [Id] int NOT NULL IDENTITY,
    [Mode] int NOT NULL,
    [RequiredRoles] nvarchar(1000) NULL,
    [AllowRememberDevice] bit NOT NULL,
    [AllowPasswordReset] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_TwoFactorSettings] PRIMARY KEY ([Id])
);

IF NOT EXISTS (SELECT 1 FROM [TwoFactorSettings])
    INSERT INTO [TwoFactorSettings] ([Mode], [RequiredRoles], [AllowRememberDevice], [AllowPasswordReset],
        [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (0, NULL, 1, 1, N'Seed', SYSUTCDATETIME(), N'Seed', SYSUTCDATETIME(), N'');
