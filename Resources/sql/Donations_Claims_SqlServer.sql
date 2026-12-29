-- ============================================================================
-- Donations - SQL SERVER (permissions; same content as the PostgreSQL script)
-- Finance > Donations (Donations, Donors, Setup). Every permission is granted to every SuperAdmin.
--
-- IDEMPOTENT: safe to re-run. Run AFTER Donations_SqlServer.sql (auto-applied by SchemaBootstrapper).
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM [ProjectModules] WHERE [ModuleName] = N'Finance')
    INSERT INTO [ProjectModules] ([ModuleName], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Finance', 1, N'Finance', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Module_Finance INT = (SELECT [Id] FROM [ProjectModules] WHERE [ModuleName] = N'Finance');

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'Donations' AND [ProjectModuleId] = @Module_Finance)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Donations', @Module_Finance, 1, N'Donations', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_Donations INT = (SELECT [Id] FROM [ProjectSubModules] WHERE [SubModuleName] = N'Donations' AND [ProjectModuleId] = @Module_Finance);

MERGE INTO [ClaimStores] AS tgt
USING (VALUES
    (N'View Donations', N'IndexDonationsPolicy'),
    (N'Record Donations', N'CreateDonationsPolicy'),
    (N'Edit Donations', N'EditDonationsPolicy'),
    (N'Cancel Donations', N'CancelDonationsPolicy'),
    (N'View Donors', N'IndexDonorsPolicy'),
    (N'Manage Donors', N'ManageDonorsPolicy'),
    (N'Manage Donation Setup', N'ManageDonationFundsPolicy')
) AS src ([ClaimType], [ClaimValue])
ON tgt.[ClaimValue] = src.[ClaimValue] AND tgt.[ClaimType] = src.[ClaimType]
WHEN NOT MATCHED THEN
    INSERT ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (src.[ClaimType], src.[ClaimValue], @Sub_Donations, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

-- Grant every Donations permission to every SuperAdmin.
INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
SELECT ur.[UserId], p.[ClaimType], p.[ClaimValue]
FROM [AspNetUserRoles] ur
JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[NormalizedName] = N'SUPERADMIN'
CROSS JOIN (VALUES
    (N'View Donations', N'IndexDonationsPolicy'),
    (N'Record Donations', N'CreateDonationsPolicy'),
    (N'Edit Donations', N'EditDonationsPolicy'),
    (N'Cancel Donations', N'CancelDonationsPolicy'),
    (N'View Donors', N'IndexDonorsPolicy'),
    (N'Manage Donors', N'ManageDonorsPolicy'),
    (N'Manage Donation Setup', N'ManageDonationFundsPolicy')) p([ClaimType], [ClaimValue])
WHERE NOT EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                  WHERE c.[UserId] = ur.[UserId] AND c.[ClaimType] = p.[ClaimType] AND c.[ClaimValue] = p.[ClaimValue]);
