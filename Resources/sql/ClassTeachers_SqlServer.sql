-- ============================================================================
-- Class teachers - SQL SERVER
-- 1. Table ClassTeacherAssignments: time-bound class / section teacher periods (history kept,
--    one current row per class or section, enforced by two filtered unique indexes).
-- 2. Permissions "View Class Teachers" (IndexClassTeachersPolicy) and "Manage Class Teachers"
--    (ManageClassTeachersPolicy) under Admin > Academic, granted to every SuperAdmin.
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Run BEFORE deploying 3.0.0.
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- Generated from the EF model (ApplicationDbContext) - keep both provider scripts in step.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'[ClassTeacherAssignments]', N'U') IS NULL
BEGIN
    CREATE TABLE [ClassTeacherAssignments] (
        [Id] int NOT NULL IDENTITY,
        [AcademicClassId] int NOT NULL,
        [AcademicSectionId] int NULL,
        [EmployeeId] int NOT NULL,
        [CanManageAttendance] bit NOT NULL,
        [StartDate] datetime2 NOT NULL,
        [EndDate] datetime2 NULL,
        [EndReason] nvarchar(20) NULL,
        [EndedBy] nvarchar(450) NULL,
        [Note] nvarchar(500) NULL,
        [CreatedBy] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [EditedBy] nvarchar(max) NULL,
        [EditedAt] datetime2 NOT NULL,
        [MACAddress] nvarchar(max) NULL,
        CONSTRAINT [PK_ClassTeacherAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ClassTeacherAssignments_AcademicClass_AcademicClassId] FOREIGN KEY ([AcademicClassId]) REFERENCES [AcademicClass] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClassTeacherAssignments_AcademicSection_AcademicSectionId] FOREIGN KEY ([AcademicSectionId]) REFERENCES [AcademicSection] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClassTeacherAssignments_Employee_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employee] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ClassTeacherAssignments_AcademicClassId_AcademicSectionId_EndDate' AND [object_id] = OBJECT_ID(N'[ClassTeacherAssignments]'))
    CREATE INDEX [IX_ClassTeacherAssignments_AcademicClassId_AcademicSectionId_EndDate] ON [ClassTeacherAssignments] ([AcademicClassId], [AcademicSectionId], [EndDate]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ClassTeacherAssignments_EmployeeId_EndDate' AND [object_id] = OBJECT_ID(N'[ClassTeacherAssignments]'))
    CREATE INDEX [IX_ClassTeacherAssignments_EmployeeId_EndDate] ON [ClassTeacherAssignments] ([EmployeeId], [EndDate]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_ClassTeacherAssignments_CurrentClass' AND [object_id] = OBJECT_ID(N'[ClassTeacherAssignments]'))
    CREATE UNIQUE INDEX [UX_ClassTeacherAssignments_CurrentClass] ON [ClassTeacherAssignments] ([AcademicClassId]) WHERE [EndDate] IS NULL AND [AcademicSectionId] IS NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_ClassTeacherAssignments_CurrentSection' AND [object_id] = OBJECT_ID(N'[ClassTeacherAssignments]'))
    CREATE UNIQUE INDEX [UX_ClassTeacherAssignments_CurrentSection] ON [ClassTeacherAssignments] ([AcademicSectionId]) WHERE [EndDate] IS NULL AND [AcademicSectionId] IS NOT NULL;

-- Permissions, filed under Admin > Academic.
IF NOT EXISTS (SELECT 1 FROM [ProjectModules] WHERE [ModuleName] = N'Administration')
    INSERT INTO [ProjectModules] ([ModuleName], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Administration', 1, N'Admin', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Module_Administration INT = (SELECT [Id] FROM [ProjectModules] WHERE [ModuleName] = N'Administration');

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'AcademicSetup' AND [ProjectModuleId] = @Module_Administration)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'AcademicSetup', @Module_Administration, 1, N'Academic', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_AcademicSetup INT = (SELECT [Id] FROM [ProjectSubModules] WHERE [SubModuleName] = N'AcademicSetup' AND [ProjectModuleId] = @Module_Administration);

IF NOT EXISTS (SELECT 1 FROM [ClaimStores] WHERE [ClaimValue] = N'IndexClassTeachersPolicy' AND [ClaimType] = N'View Class Teachers')
    INSERT INTO [ClaimStores] ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'View Class Teachers', N'IndexClassTeachersPolicy', @Sub_AcademicSetup, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
IF NOT EXISTS (SELECT 1 FROM [ClaimStores] WHERE [ClaimValue] = N'ManageClassTeachersPolicy' AND [ClaimType] = N'Manage Class Teachers')
    INSERT INTO [ClaimStores] ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Manage Class Teachers', N'ManageClassTeachersPolicy', @Sub_AcademicSetup, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

-- Grant both to every SuperAdmin.
INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
SELECT ur.[UserId], p.[ClaimType], p.[ClaimValue]
FROM [AspNetUserRoles] ur
JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[NormalizedName] = N'SUPERADMIN'
CROSS JOIN (VALUES (N'View Class Teachers', N'IndexClassTeachersPolicy'),
                   (N'Manage Class Teachers', N'ManageClassTeachersPolicy')) p([ClaimType], [ClaimValue])
WHERE NOT EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                  WHERE c.[UserId] = ur.[UserId] AND c.[ClaimType] = p.[ClaimType] AND c.[ClaimValue] = p.[ClaimValue]);
