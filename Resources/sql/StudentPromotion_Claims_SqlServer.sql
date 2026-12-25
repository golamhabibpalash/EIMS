-- ============================================================================
-- Student Promotion - SQL SERVER (permissions; same content as the PostgreSQL script)
-- Adds "View Student Promotion" and "Promote Students" under StudentManagement > StudentRecords
-- (menu Students > Records > Promotion) and grants both to every SuperAdmin.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Auto-applied on boot by SchemaBootstrapper.
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM [ProjectModules] WHERE [ModuleName] = N'StudentManagement')
    INSERT INTO [ProjectModules] ([ModuleName], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'StudentManagement', 1, N'Students', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Module_Students INT = (SELECT MIN([Id]) FROM [ProjectModules] WHERE [ModuleName] = N'StudentManagement');

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'StudentRecords' AND [ProjectModuleId] = @Module_Students)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'StudentRecords', @Module_Students, 1, N'Records', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_Records INT = (SELECT MIN([Id]) FROM [ProjectSubModules] WHERE [SubModuleName] = N'StudentRecords' AND [ProjectModuleId] = @Module_Students);

IF NOT EXISTS (SELECT 1 FROM [ClaimStores] WHERE [ClaimValue] = N'ViewStudentPromotionsPolicy' AND [ClaimType] = N'View Student Promotion')
    INSERT INTO [ClaimStores] ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'View Student Promotion', N'ViewStudentPromotionsPolicy', @Sub_Records, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

-- Grant it to every SuperAdmin.
INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
SELECT ur.[UserId], N'View Student Promotion', N'ViewStudentPromotionsPolicy'
FROM [AspNetUserRoles] ur
JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[NormalizedName] = N'SUPERADMIN'
WHERE NOT EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                  WHERE c.[UserId] = ur.[UserId] AND c.[ClaimType] = N'View Student Promotion' AND c.[ClaimValue] = N'ViewStudentPromotionsPolicy');

IF NOT EXISTS (SELECT 1 FROM [ClaimStores] WHERE [ClaimValue] = N'PromoteStudentsPolicy' AND [ClaimType] = N'Promote Students')
    INSERT INTO [ClaimStores] ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Promote Students', N'PromoteStudentsPolicy', @Sub_Records, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

-- Grant it to every SuperAdmin.
INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
SELECT ur.[UserId], N'Promote Students', N'PromoteStudentsPolicy'
FROM [AspNetUserRoles] ur
JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[NormalizedName] = N'SUPERADMIN'
WHERE NOT EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                  WHERE c.[UserId] = ur.[UserId] AND c.[ClaimType] = N'Promote Students' AND c.[ClaimValue] = N'PromoteStudentsPolicy');

