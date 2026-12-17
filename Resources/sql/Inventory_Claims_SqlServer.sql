-- ============================================================================
-- Inventory - SQL SERVER (permissions + menu module; same content as the PostgreSQL script)
-- Adds the Inventory module (Setup / Stock / Reports) and its permissions. Every permission is
-- granted to every SuperAdmin.
--
-- IDEMPOTENT: safe to re-run. Run AFTER Inventory_SqlServer.sql (auto-applied by SchemaBootstrapper).
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM [ProjectModules] WHERE [ModuleName] = N'Inventory')
    INSERT INTO [ProjectModules] ([ModuleName], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Inventory', 1, N'Inventory', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Module_Inventory INT = (SELECT [Id] FROM [ProjectModules] WHERE [ModuleName] = N'Inventory');

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'InventorySetup' AND [ProjectModuleId] = @Module_Inventory)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'InventorySetup', @Module_Inventory, 1, N'Setup', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_InventorySetup INT = (SELECT [Id] FROM [ProjectSubModules] WHERE [SubModuleName] = N'InventorySetup' AND [ProjectModuleId] = @Module_Inventory);

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'InventoryStock' AND [ProjectModuleId] = @Module_Inventory)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'InventoryStock', @Module_Inventory, 1, N'Stock', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_InventoryStock INT = (SELECT [Id] FROM [ProjectSubModules] WHERE [SubModuleName] = N'InventoryStock' AND [ProjectModuleId] = @Module_Inventory);

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'InventoryReports' AND [ProjectModuleId] = @Module_Inventory)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'InventoryReports', @Module_Inventory, 1, N'Reports', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_InventoryReports INT = (SELECT [Id] FROM [ProjectSubModules] WHERE [SubModuleName] = N'InventoryReports' AND [ProjectModuleId] = @Module_Inventory);

MERGE INTO [ClaimStores] AS tgt
USING (VALUES
    (N'Manage Inventory Setup', N'SetupInventoryPolicy')
) AS src ([ClaimType], [ClaimValue])
ON tgt.[ClaimValue] = src.[ClaimValue] AND tgt.[ClaimType] = src.[ClaimType]
WHEN NOT MATCHED THEN
    INSERT ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (src.[ClaimType], src.[ClaimValue], @Sub_InventorySetup, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

MERGE INTO [ClaimStores] AS tgt
USING (VALUES
    (N'View Inventory', N'IndexInventoryPolicy'),
    (N'Inventory Purchases', N'PurchaseInventoryPolicy'),
    (N'Issue Inventory Stock', N'IssueInventoryPolicy'),
    (N'Record Inventory Damage', N'DamageInventoryPolicy'),
    (N'Approve Inventory Damage', N'ApproveDamageInventoryPolicy'),
    (N'Cancel Inventory Entries', N'CancelInventoryPolicy')
) AS src ([ClaimType], [ClaimValue])
ON tgt.[ClaimValue] = src.[ClaimValue] AND tgt.[ClaimType] = src.[ClaimType]
WHEN NOT MATCHED THEN
    INSERT ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (src.[ClaimType], src.[ClaimValue], @Sub_InventoryStock, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

-- Grant every Inventory permission to every SuperAdmin.
INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
SELECT ur.[UserId], p.[ClaimType], p.[ClaimValue]
FROM [AspNetUserRoles] ur
JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[NormalizedName] = N'SUPERADMIN'
CROSS JOIN (VALUES
    (N'Manage Inventory Setup', N'SetupInventoryPolicy'),
    (N'View Inventory', N'IndexInventoryPolicy'),
    (N'Inventory Purchases', N'PurchaseInventoryPolicy'),
    (N'Issue Inventory Stock', N'IssueInventoryPolicy'),
    (N'Record Inventory Damage', N'DamageInventoryPolicy'),
    (N'Approve Inventory Damage', N'ApproveDamageInventoryPolicy'),
    (N'Cancel Inventory Entries', N'CancelInventoryPolicy')) p([ClaimType], [ClaimValue])
WHERE NOT EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                  WHERE c.[UserId] = ur.[UserId] AND c.[ClaimType] = p.[ClaimType] AND c.[ClaimValue] = p.[ClaimValue]);
