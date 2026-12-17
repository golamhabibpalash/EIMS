-- ============================================================================
-- Inventory - POSTGRESQL (permissions + menu module; same content as the SQL Server script)
-- Adds the Inventory module (Setup / Stock / Reports) and its permissions. Every permission is
-- granted to every SuperAdmin.
--
-- IDEMPOTENT: safe to re-run. Run AFTER Inventory_PostgreSQL.sql (auto-applied by SchemaBootstrapper).
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================
DO $$
DECLARE
    module_id integer;
    sub_setup integer;
    sub_stock integer;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM "ProjectModules" WHERE "ModuleName" = 'Inventory') THEN
        INSERT INTO "ProjectModules" ("ModuleName", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Inventory', true, 'Inventory', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT "Id" INTO module_id FROM "ProjectModules" WHERE "ModuleName" = 'Inventory';

    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'InventorySetup' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('InventorySetup', module_id, true, 'Setup', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'InventoryStock' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('InventoryStock', module_id, true, 'Stock', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'InventoryReports' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('InventoryReports', module_id, true, 'Reports', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;

    SELECT "Id" INTO sub_setup FROM "ProjectSubModules" WHERE "SubModuleName" = 'InventorySetup' AND "ProjectModuleId" = module_id;
    SELECT "Id" INTO sub_stock FROM "ProjectSubModules" WHERE "SubModuleName" = 'InventoryStock' AND "ProjectModuleId" = module_id;

    INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
    SELECT p.claim_type, p.claim_value, sub_setup, 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', ''
    FROM (VALUES
        ('Manage Inventory Setup', 'SetupInventoryPolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "ClaimStores" c WHERE c."ClaimValue" = p.claim_value AND c."ClaimType" = p.claim_type);

    INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
    SELECT p.claim_type, p.claim_value, sub_stock, 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', ''
    FROM (VALUES
        ('View Inventory', 'IndexInventoryPolicy'),
        ('Inventory Purchases', 'PurchaseInventoryPolicy'),
        ('Issue Inventory Stock', 'IssueInventoryPolicy'),
        ('Record Inventory Damage', 'DamageInventoryPolicy'),
        ('Approve Inventory Damage', 'ApproveDamageInventoryPolicy'),
        ('Cancel Inventory Entries', 'CancelInventoryPolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "ClaimStores" c WHERE c."ClaimValue" = p.claim_value AND c."ClaimType" = p.claim_type);

    -- Grant every Inventory permission to every SuperAdmin.
    INSERT INTO "AspNetUserClaims" ("UserId", "ClaimType", "ClaimValue")
    SELECT ur."UserId", p.claim_type, p.claim_value
    FROM "AspNetUserRoles" ur
    JOIN "AspNetRoles" r ON r."Id" = ur."RoleId" AND r."NormalizedName" = 'SUPERADMIN'
    CROSS JOIN (VALUES
        ('Manage Inventory Setup', 'SetupInventoryPolicy'),
        ('View Inventory', 'IndexInventoryPolicy'),
        ('Inventory Purchases', 'PurchaseInventoryPolicy'),
        ('Issue Inventory Stock', 'IssueInventoryPolicy'),
        ('Record Inventory Damage', 'DamageInventoryPolicy'),
        ('Approve Inventory Damage', 'ApproveDamageInventoryPolicy'),
        ('Cancel Inventory Entries', 'CancelInventoryPolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "AspNetUserClaims" c
                      WHERE c."UserId" = ur."UserId" AND c."ClaimType" = p.claim_type AND c."ClaimValue" = p.claim_value);
END $$;
