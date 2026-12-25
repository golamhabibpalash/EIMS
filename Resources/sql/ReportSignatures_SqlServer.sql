-- ============================================================================
-- Signatures - SQL SERVER (schema; same content as the PostgreSQL script)
-- Creates ReportSignatures: the signatures printed on Admit Cards and Mark Sheets, managed in
-- Admin > Institute > Signatures. Document: 1 = Admit Card, 2 = Mark Sheet. Images live in the
-- school's private Signatures folder. Permissions: ReportSignatures_Claims_SqlServer.sql.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Auto-applied on boot by SchemaBootstrapper.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'[ReportSignatures]', N'U') IS NULL
CREATE TABLE [ReportSignatures] (
    [Id] int NOT NULL IDENTITY,
    [Document] int NOT NULL,
    [Title] nvarchar(100) NOT NULL,
    [SignerName] nvarchar(100) NULL,
    [ImageFile] nvarchar(50) NULL,
    [IsActive] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_ReportSignatures] PRIMARY KEY ([Id])
);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ReportSignatures_Document' AND [object_id] = OBJECT_ID(N'[ReportSignatures]'))
    CREATE INDEX [IX_ReportSignatures_Document] ON [ReportSignatures] ([Document], [IsActive]);
