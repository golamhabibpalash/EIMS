-- ============================================================================
-- Signatures - SQL SERVER (permissions; same content as the PostgreSQL script)
-- Adds "View Signatures" and "Manage Signatures" under Administration > InstituteSetup and grants
-- both to every SuperAdmin.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Auto-applied on boot by SchemaBootstrapper.
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM [ProjectModules] WHERE [ModuleName] = N'Administration')
    INSERT INTO [ProjectModules] ([ModuleName], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Administration', 1, N'Admin', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Module_Admin INT = (SELECT MIN([Id]) FROM [ProjectModules] WHERE [ModuleName] = N'Administration');

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'InstituteSetup' AND [ProjectModuleId] = @Module_Admin)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'InstituteSetup', @Module_Admin, 1, N'Institute', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_Institute INT = (SELECT MIN([Id]) FROM [ProjectSubModules] WHERE [SubModuleName] = N'InstituteSetup' AND [ProjectModuleId] = @Module_Admin);

IF NOT EXISTS (SELECT 1 FROM [ClaimStores] WHERE [ClaimValue] = N'ViewReportSignaturesPolicy' AND [ClaimType] = N'View Signatures')
    INSERT INTO [ClaimStores] ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'View Signatures', N'ViewReportSignaturesPolicy', @Sub_Institute, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

-- Grant it to every SuperAdmin.
INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
SELECT ur.[UserId], N'View Signatures', N'ViewReportSignaturesPolicy'
FROM [AspNetUserRoles] ur
JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[NormalizedName] = N'SUPERADMIN'
WHERE NOT EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                  WHERE c.[UserId] = ur.[UserId] AND c.[ClaimType] = N'View Signatures' AND c.[ClaimValue] = N'ViewReportSignaturesPolicy');

IF NOT EXISTS (SELECT 1 FROM [ClaimStores] WHERE [ClaimValue] = N'ManageReportSignaturesPolicy' AND [ClaimType] = N'Manage Signatures')
    INSERT INTO [ClaimStores] ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Manage Signatures', N'ManageReportSignaturesPolicy', @Sub_Institute, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

-- Grant it to every SuperAdmin.
INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
SELECT ur.[UserId], N'Manage Signatures', N'ManageReportSignaturesPolicy'
FROM [AspNetUserRoles] ur
JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[NormalizedName] = N'SUPERADMIN'
WHERE NOT EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                  WHERE c.[UserId] = ur.[UserId] AND c.[ClaimType] = N'Manage Signatures' AND c.[ClaimValue] = N'ManageReportSignaturesPolicy');

