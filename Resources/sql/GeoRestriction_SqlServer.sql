-- ============================================================================
-- Country Access - SQL SERVER (schema; same content as the PostgreSQL script)
-- Creates GeoRestrictionSettings (one row) and seeds it SWITCHED OFF, with Bangladesh as the
-- full-access country and the usual countries of Bangladeshi families abroad. Edited in
-- Admin > Security Setup > Country Access. Permission: GeoRestriction_Claims_SqlServer.sql.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Auto-applied on boot by SchemaBootstrapper.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'[GeoRestrictionSettings]', N'U') IS NULL
CREATE TABLE [GeoRestrictionSettings] (
    [Id] int NOT NULL IDENTITY,
    [IsEnabled] bit NOT NULL,
    [HomeCountries] nvarchar(1000) NULL,
    [AbroadCountries] nvarchar(1000) NULL,
    [OtherCountriesMode] int NOT NULL,
    [AbroadSignInLimit] int NOT NULL,
    [AllowUnknown] bit NOT NULL,
    [AllowedIps] nvarchar(2000) NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_GeoRestrictionSettings] PRIMARY KEY ([Id])
);

IF NOT EXISTS (SELECT 1 FROM [GeoRestrictionSettings])
    INSERT INTO [GeoRestrictionSettings] ([IsEnabled], [HomeCountries], [AbroadCountries], [OtherCountriesMode], [AbroadSignInLimit],
        [AllowUnknown], [AllowedIps], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (0, N'BD', N'SA,AE,QA,KW,OM,BH,MY,SG,MV,JP,KR,GB,IT,DE,FR,US,CA,AU', 1, 5,
        1, NULL, N'Seed', SYSUTCDATETIME(), N'Seed', SYSUTCDATETIME(), N'');
