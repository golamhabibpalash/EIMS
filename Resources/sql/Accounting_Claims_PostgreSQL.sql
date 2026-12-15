-- ============================================================================
-- Accounts + Expenses - POSTGRESQL (permissions; same content as the SQL Server script)
-- Finance > Accounts (Chart, Vouchers, Ledger, Trial Balance) and Finance > Expenses
-- (Expenses, Expense Types). Every permission is granted to every SuperAdmin.
--
-- IDEMPOTENT: safe to re-run. Run AFTER Accounting_PostgreSQL.sql (auto-applied by SchemaBootstrapper).
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================
DO $$
DECLARE
    module_id integer;
    acc_id integer;
    exp_id integer;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM "ProjectModules" WHERE "ModuleName" = 'Finance') THEN
        INSERT INTO "ProjectModules" ("ModuleName", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Finance', true, 'Finance', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT "Id" INTO module_id FROM "ProjectModules" WHERE "ModuleName" = 'Finance';

    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'Accounts' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Accounts', module_id, true, 'Accounts', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT "Id" INTO acc_id FROM "ProjectSubModules" WHERE "SubModuleName" = 'Accounts' AND "ProjectModuleId" = module_id;

    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'Expenses' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Expenses', module_id, true, 'Expenses', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT "Id" INTO exp_id FROM "ProjectSubModules" WHERE "SubModuleName" = 'Expenses' AND "ProjectModuleId" = module_id;

    INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
    SELECT p.claim_type, p.claim_value, acc_id, 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', ''
    FROM (VALUES
        ('View Chart of Accounts', 'IndexAccountHeadsPolicy'),
        ('Manage Chart of Accounts', 'ManageAccountHeadsPolicy'),
        ('View Vouchers', 'IndexVouchersPolicy'),
        ('Create Vouchers', 'CreateVouchersPolicy'),
        ('Cancel Vouchers', 'CancelVouchersPolicy'),
        ('View Ledger', 'IndexLedgerPolicy'),
        ('View Trial Balance', 'IndexTrialBalancePolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "ClaimStores" c WHERE c."ClaimValue" = p.claim_value AND c."ClaimType" = p.claim_type);

    INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
    SELECT p.claim_type, p.claim_value, exp_id, 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', ''
    FROM (VALUES
        ('View Expenses', 'IndexExpensesPolicy'),
        ('Create Expenses', 'CreateExpensesPolicy'),
        ('Edit Expenses', 'EditExpensesPolicy'),
        ('Delete Expenses', 'DeleteExpensesPolicy'),
        ('View Expense Types', 'IndexExpensTypesPolicy'),
        ('Details Expense Types', 'DetailsExpensTypesPolicy'),
        ('Create Expense Types', 'CreateExpensTypesPolicy'),
        ('Edit Expense Types', 'EditExpensTypesPolicy'),
        ('Delete Expense Types', 'DeleteExpensTypesPolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "ClaimStores" c WHERE c."ClaimValue" = p.claim_value AND c."ClaimType" = p.claim_type);

    -- Grant every Accounts / Expenses permission to every SuperAdmin.
    INSERT INTO "AspNetUserClaims" ("UserId", "ClaimType", "ClaimValue")
    SELECT ur."UserId", p.claim_type, p.claim_value
    FROM "AspNetUserRoles" ur
    JOIN "AspNetRoles" r ON r."Id" = ur."RoleId" AND r."NormalizedName" = 'SUPERADMIN'
    CROSS JOIN (VALUES
        ('View Chart of Accounts', 'IndexAccountHeadsPolicy'),
        ('Manage Chart of Accounts', 'ManageAccountHeadsPolicy'),
        ('View Vouchers', 'IndexVouchersPolicy'),
        ('Create Vouchers', 'CreateVouchersPolicy'),
        ('Cancel Vouchers', 'CancelVouchersPolicy'),
        ('View Ledger', 'IndexLedgerPolicy'),
        ('View Trial Balance', 'IndexTrialBalancePolicy'),
        ('View Expenses', 'IndexExpensesPolicy'),
        ('Create Expenses', 'CreateExpensesPolicy'),
        ('Edit Expenses', 'EditExpensesPolicy'),
        ('Delete Expenses', 'DeleteExpensesPolicy'),
        ('View Expense Types', 'IndexExpensTypesPolicy'),
        ('Details Expense Types', 'DetailsExpensTypesPolicy'),
        ('Create Expense Types', 'CreateExpensTypesPolicy'),
        ('Edit Expense Types', 'EditExpensTypesPolicy'),
        ('Delete Expense Types', 'DeleteExpensTypesPolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "AspNetUserClaims" c
                      WHERE c."UserId" = ur."UserId" AND c."ClaimType" = p.claim_type AND c."ClaimValue" = p.claim_value);

    -- The Finance > Due sub-module was once labelled "Deu (Fees)".
    UPDATE "ProjectSubModules" SET "Remarks" = 'Due (Fees)' WHERE "SubModuleName" = 'DueAmount' AND "Remarks" = 'Deu (Fees)';
END $$;
