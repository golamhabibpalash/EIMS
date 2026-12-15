-- ============================================================================
-- Accounts + Expenses - SQL SERVER (permissions; same content as the PostgreSQL script)
-- Finance > Accounts (Chart, Vouchers, Ledger, Trial Balance) and Finance > Expenses
-- (Expenses, Expense Types). Every permission is granted to every SuperAdmin.
--
-- IDEMPOTENT: safe to re-run. Run AFTER Accounting_SqlServer.sql (auto-applied by SchemaBootstrapper).
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM [ProjectModules] WHERE [ModuleName] = N'Finance')
    INSERT INTO [ProjectModules] ([ModuleName], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Finance', 1, N'Finance', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Module_Finance INT = (SELECT [Id] FROM [ProjectModules] WHERE [ModuleName] = N'Finance');

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'Accounts' AND [ProjectModuleId] = @Module_Finance)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Accounts', @Module_Finance, 1, N'Accounts', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_Accounts INT = (SELECT [Id] FROM [ProjectSubModules] WHERE [SubModuleName] = N'Accounts' AND [ProjectModuleId] = @Module_Finance);

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'Expenses' AND [ProjectModuleId] = @Module_Finance)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Expenses', @Module_Finance, 1, N'Expenses', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_Expenses INT = (SELECT [Id] FROM [ProjectSubModules] WHERE [SubModuleName] = N'Expenses' AND [ProjectModuleId] = @Module_Finance);

MERGE INTO [ClaimStores] AS tgt
USING (VALUES
    (N'View Chart of Accounts', N'IndexAccountHeadsPolicy'),
    (N'Manage Chart of Accounts', N'ManageAccountHeadsPolicy'),
    (N'View Vouchers', N'IndexVouchersPolicy'),
    (N'Create Vouchers', N'CreateVouchersPolicy'),
    (N'Cancel Vouchers', N'CancelVouchersPolicy'),
    (N'View Ledger', N'IndexLedgerPolicy'),
    (N'View Trial Balance', N'IndexTrialBalancePolicy')
) AS src ([ClaimType], [ClaimValue])
ON tgt.[ClaimValue] = src.[ClaimValue] AND tgt.[ClaimType] = src.[ClaimType]
WHEN NOT MATCHED THEN
    INSERT ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (src.[ClaimType], src.[ClaimValue], @Sub_Accounts, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

MERGE INTO [ClaimStores] AS tgt
USING (VALUES
    (N'View Expenses', N'IndexExpensesPolicy'),
    (N'Create Expenses', N'CreateExpensesPolicy'),
    (N'Edit Expenses', N'EditExpensesPolicy'),
    (N'Delete Expenses', N'DeleteExpensesPolicy'),
    (N'View Expense Types', N'IndexExpensTypesPolicy'),
    (N'Details Expense Types', N'DetailsExpensTypesPolicy'),
    (N'Create Expense Types', N'CreateExpensTypesPolicy'),
    (N'Edit Expense Types', N'EditExpensTypesPolicy'),
    (N'Delete Expense Types', N'DeleteExpensTypesPolicy')
) AS src ([ClaimType], [ClaimValue])
ON tgt.[ClaimValue] = src.[ClaimValue] AND tgt.[ClaimType] = src.[ClaimType]
WHEN NOT MATCHED THEN
    INSERT ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (src.[ClaimType], src.[ClaimValue], @Sub_Expenses, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

-- Grant every Accounts / Expenses permission to every SuperAdmin.
INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
SELECT ur.[UserId], p.[ClaimType], p.[ClaimValue]
FROM [AspNetUserRoles] ur
JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[NormalizedName] = N'SUPERADMIN'
CROSS JOIN (VALUES
    (N'View Chart of Accounts', N'IndexAccountHeadsPolicy'),
    (N'Manage Chart of Accounts', N'ManageAccountHeadsPolicy'),
    (N'View Vouchers', N'IndexVouchersPolicy'),
    (N'Create Vouchers', N'CreateVouchersPolicy'),
    (N'Cancel Vouchers', N'CancelVouchersPolicy'),
    (N'View Ledger', N'IndexLedgerPolicy'),
    (N'View Trial Balance', N'IndexTrialBalancePolicy'),
    (N'View Expenses', N'IndexExpensesPolicy'),
    (N'Create Expenses', N'CreateExpensesPolicy'),
    (N'Edit Expenses', N'EditExpensesPolicy'),
    (N'Delete Expenses', N'DeleteExpensesPolicy'),
    (N'View Expense Types', N'IndexExpensTypesPolicy'),
    (N'Details Expense Types', N'DetailsExpensTypesPolicy'),
    (N'Create Expense Types', N'CreateExpensTypesPolicy'),
    (N'Edit Expense Types', N'EditExpensTypesPolicy'),
    (N'Delete Expense Types', N'DeleteExpensTypesPolicy')) p([ClaimType], [ClaimValue])
WHERE NOT EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                  WHERE c.[UserId] = ur.[UserId] AND c.[ClaimType] = p.[ClaimType] AND c.[ClaimValue] = p.[ClaimValue]);

-- The Finance > Due sub-module was once labelled "Deu (Fees)".
UPDATE [ProjectSubModules] SET [Remarks] = N'Due (Fees)' WHERE [SubModuleName] = N'DueAmount' AND [Remarks] = N'Deu (Fees)';
