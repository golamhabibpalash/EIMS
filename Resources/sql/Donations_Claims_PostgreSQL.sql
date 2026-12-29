-- ============================================================================
-- Donations - POSTGRESQL (permissions; same content as the SQL Server script)
-- Finance > Donations (Donations, Donors, Setup). Every permission is granted to every SuperAdmin.
--
-- IDEMPOTENT: safe to re-run. Run AFTER Donations_PostgreSQL.sql (auto-applied by SchemaBootstrapper).
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================
DO $$
DECLARE
    module_id integer;
    sub_id integer;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM "ProjectModules" WHERE "ModuleName" = 'Finance') THEN
        INSERT INTO "ProjectModules" ("ModuleName", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Finance', true, 'Finance', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT "Id" INTO module_id FROM "ProjectModules" WHERE "ModuleName" = 'Finance';

    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'Donations' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Donations', module_id, true, 'Donations', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT "Id" INTO sub_id FROM "ProjectSubModules" WHERE "SubModuleName" = 'Donations' AND "ProjectModuleId" = module_id;

    INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
    SELECT p.claim_type, p.claim_value, sub_id, 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', ''
    FROM (VALUES
        ('View Donations', 'IndexDonationsPolicy'),
        ('Record Donations', 'CreateDonationsPolicy'),
        ('Edit Donations', 'EditDonationsPolicy'),
        ('Cancel Donations', 'CancelDonationsPolicy'),
        ('View Donors', 'IndexDonorsPolicy'),
        ('Manage Donors', 'ManageDonorsPolicy'),
        ('Manage Donation Setup', 'ManageDonationFundsPolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "ClaimStores" c WHERE c."ClaimValue" = p.claim_value AND c."ClaimType" = p.claim_type);

    -- Grant every Donations permission to every SuperAdmin.
    INSERT INTO "AspNetUserClaims" ("UserId", "ClaimType", "ClaimValue")
    SELECT ur."UserId", p.claim_type, p.claim_value
    FROM "AspNetUserRoles" ur
    JOIN "AspNetRoles" r ON r."Id" = ur."RoleId" AND r."NormalizedName" = 'SUPERADMIN'
    CROSS JOIN (VALUES
        ('View Donations', 'IndexDonationsPolicy'),
        ('Record Donations', 'CreateDonationsPolicy'),
        ('Edit Donations', 'EditDonationsPolicy'),
        ('Cancel Donations', 'CancelDonationsPolicy'),
        ('View Donors', 'IndexDonorsPolicy'),
        ('Manage Donors', 'ManageDonorsPolicy'),
        ('Manage Donation Setup', 'ManageDonationFundsPolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "AspNetUserClaims" c
                      WHERE c."UserId" = ur."UserId" AND c."ClaimType" = p.claim_type AND c."ClaimValue" = p.claim_value);
END $$;
