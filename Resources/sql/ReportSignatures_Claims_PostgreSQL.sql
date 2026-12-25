-- ============================================================================
-- Signatures - POSTGRESQL (permissions; same content as the SQL Server script)
-- Adds "View Signatures" and "Manage Signatures" under Administration > InstituteSetup and grants
-- both to every SuperAdmin.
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

    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'InstituteSetup' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('InstituteSetup', module_id, true, 'Institute', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT MIN("Id") INTO sub_id FROM "ProjectSubModules" WHERE "SubModuleName" = 'InstituteSetup' AND "ProjectModuleId" = module_id;

    IF NOT EXISTS (SELECT 1 FROM "ClaimStores" WHERE "ClaimValue" = 'ViewReportSignaturesPolicy' AND "ClaimType" = 'View Signatures') THEN
        INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('View Signatures', 'ViewReportSignaturesPolicy', sub_id, 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;

    -- Grant it to every SuperAdmin.
    INSERT INTO "AspNetUserClaims" ("UserId", "ClaimType", "ClaimValue")
    SELECT ur."UserId", 'View Signatures', 'ViewReportSignaturesPolicy'
    FROM "AspNetUserRoles" ur
    JOIN "AspNetRoles" r ON r."Id" = ur."RoleId" AND r."NormalizedName" = 'SUPERADMIN'
    WHERE NOT EXISTS (SELECT 1 FROM "AspNetUserClaims" c
                      WHERE c."UserId" = ur."UserId" AND c."ClaimType" = 'View Signatures' AND c."ClaimValue" = 'ViewReportSignaturesPolicy');

    IF NOT EXISTS (SELECT 1 FROM "ClaimStores" WHERE "ClaimValue" = 'ManageReportSignaturesPolicy' AND "ClaimType" = 'Manage Signatures') THEN
        INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Manage Signatures', 'ManageReportSignaturesPolicy', sub_id, 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;

    -- Grant it to every SuperAdmin.
    INSERT INTO "AspNetUserClaims" ("UserId", "ClaimType", "ClaimValue")
    SELECT ur."UserId", 'Manage Signatures', 'ManageReportSignaturesPolicy'
    FROM "AspNetUserRoles" ur
    JOIN "AspNetRoles" r ON r."Id" = ur."RoleId" AND r."NormalizedName" = 'SUPERADMIN'
    WHERE NOT EXISTS (SELECT 1 FROM "AspNetUserClaims" c
                      WHERE c."UserId" = ur."UserId" AND c."ClaimType" = 'Manage Signatures' AND c."ClaimValue" = 'ManageReportSignaturesPolicy');
END $$;
