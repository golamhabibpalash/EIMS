-- ============================================================================
-- Country Access - POSTGRESQL (permission; same content as the SQL Server script)
-- Adds "Manage Country Access" under Administration > SecuritySetup and grants it to every SuperAdmin.
--
-- IDEMPOTENT: safe to re-run. Auto-applied on boot by SchemaBootstrapper.
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================
DO $$
DECLARE
    module_id integer;
    sub_id integer;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM "ProjectModules" WHERE "ModuleName" = 'Administration') THEN
        INSERT INTO "ProjectModules" ("ModuleName", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Administration', true, 'Admin', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT MIN("Id") INTO module_id FROM "ProjectModules" WHERE "ModuleName" = 'Administration';

    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'SecuritySetup' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('SecuritySetup', module_id, true, 'Security', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT MIN("Id") INTO sub_id FROM "ProjectSubModules" WHERE "SubModuleName" = 'SecuritySetup' AND "ProjectModuleId" = module_id;

    IF NOT EXISTS (SELECT 1 FROM "ClaimStores" WHERE "ClaimValue" = 'ManageCountryAccessPolicy' AND "ClaimType" = 'Manage Country Access') THEN
        INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Manage Country Access', 'ManageCountryAccessPolicy', sub_id, 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;

    -- Grant it to every SuperAdmin.
    INSERT INTO "AspNetUserClaims" ("UserId", "ClaimType", "ClaimValue")
    SELECT ur."UserId", 'Manage Country Access', 'ManageCountryAccessPolicy'
    FROM "AspNetUserRoles" ur
    JOIN "AspNetRoles" r ON r."Id" = ur."RoleId" AND r."NormalizedName" = 'SUPERADMIN'
    WHERE NOT EXISTS (SELECT 1 FROM "AspNetUserClaims" c
                      WHERE c."UserId" = ur."UserId" AND c."ClaimType" = 'Manage Country Access' AND c."ClaimValue" = 'ManageCountryAccessPolicy');
END $$;
