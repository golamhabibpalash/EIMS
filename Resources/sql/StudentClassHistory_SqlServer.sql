-- ============================================================================
-- Student Promotion - SQL SERVER (schema; same content as the PostgreSQL script)
-- Creates StudentClassHistories: the class, section and roll a student had in a session, written
-- by Students > Records > Promotion (Outcome: 1 = Promoted, 2 = Kept in class, 3 = Left) with where
-- the student went. One row per student and session. Permissions: StudentPromotion_Claims_SqlServer.sql.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Auto-applied on boot by SchemaBootstrapper.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'[StudentClassHistories]', N'U') IS NULL
CREATE TABLE [StudentClassHistories] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [AcademicSessionId] int NOT NULL,
    [AcademicClassId] int NOT NULL,
    [AcademicSectionId] int NULL,
    [ClassRoll] int NOT NULL,
    [Outcome] int NOT NULL,
    [ToAcademicSessionId] int NULL,
    [ToAcademicClassId] int NULL,
    [ToAcademicSectionId] int NULL,
    [ToClassRoll] int NULL,
    [Note] nvarchar(200) NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_StudentClassHistories] PRIMARY KEY ([Id])
);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_StudentClassHistories_StudentSession' AND [object_id] = OBJECT_ID(N'[StudentClassHistories]'))
    CREATE UNIQUE INDEX [UX_StudentClassHistories_StudentSession] ON [StudentClassHistories] ([StudentId], [AcademicSessionId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_StudentClassHistories_SessionClass' AND [object_id] = OBJECT_ID(N'[StudentClassHistories]'))
    CREATE INDEX [IX_StudentClassHistories_SessionClass] ON [StudentClassHistories] ([AcademicSessionId], [AcademicClassId]);
