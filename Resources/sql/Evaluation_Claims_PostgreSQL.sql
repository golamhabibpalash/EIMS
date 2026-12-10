-- ============================================================================
-- Teacher / Employee Evaluation - POSTGRESQL (permissions; same content as the SQL Server script)
-- Seven claim-based permissions under Administration > Evaluation, granted to every SuperAdmin.
-- Voting itself needs NO claim: any authenticated student/employee who is in a period's frozen
-- eligible-voter list may vote. The claims below gate only the authority (staff) screens/APIs.
--
-- IDEMPOTENT: safe to re-run; works in DBeaver. Run AFTER Evaluation_PostgreSQL.sql.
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
    SELECT "Id" INTO module_id FROM "ProjectModules" WHERE "ModuleName" = 'Administration';

    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'Evaluation' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('Evaluation', module_id, true, 'Evaluation', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT "Id" INTO sub_id FROM "ProjectSubModules" WHERE "SubModuleName" = 'Evaluation' AND "ProjectModuleId" = module_id;

    INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
    SELECT p.claim_type, p.claim_value, sub_id, 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', ''
    FROM (VALUES
        ('View Evaluation', 'ViewEvaluationPolicy'),
        ('Manage Evaluation Templates', 'ManageEvaluationTemplatesPolicy'),
        ('Manage Evaluation Periods', 'ManageEvaluationPeriodsPolicy'),
        ('Calculate Evaluation Results', 'CalculateEvaluationResultsPolicy'),
        ('Approve Evaluation Results', 'ApproveEvaluationResultsPolicy'),
        ('Publish Evaluation Results', 'PublishEvaluationResultsPolicy'),
        ('View Evaluation Analytics', 'ViewEvaluationAnalyticsPolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "ClaimStores" c WHERE c."ClaimValue" = p.claim_value AND c."ClaimType" = p.claim_type);

    -- Grant all evaluation permissions to every SuperAdmin.
    INSERT INTO "AspNetUserClaims" ("UserId", "ClaimType", "ClaimValue")
    SELECT ur."UserId", p.claim_type, p.claim_value
    FROM "AspNetUserRoles" ur
    JOIN "AspNetRoles" r ON r."Id" = ur."RoleId" AND r."NormalizedName" = 'SUPERADMIN'
    CROSS JOIN (VALUES
        ('View Evaluation', 'ViewEvaluationPolicy'),
        ('Manage Evaluation Templates', 'ManageEvaluationTemplatesPolicy'),
        ('Manage Evaluation Periods', 'ManageEvaluationPeriodsPolicy'),
        ('Calculate Evaluation Results', 'CalculateEvaluationResultsPolicy'),
        ('Approve Evaluation Results', 'ApproveEvaluationResultsPolicy'),
        ('Publish Evaluation Results', 'PublishEvaluationResultsPolicy'),
        ('View Evaluation Analytics', 'ViewEvaluationAnalyticsPolicy')) AS p(claim_type, claim_value)
    WHERE NOT EXISTS (SELECT 1 FROM "AspNetUserClaims" c
                      WHERE c."UserId" = ur."UserId" AND c."ClaimType" = p.claim_type AND c."ClaimValue" = p.claim_value);

    -- Standalone "My Evaluations" voter menu (its own top-level module; voting needs no claim, so
    -- there are no ClaimStores rows here - the nav just needs the module/submodule to be present).
    IF NOT EXISTS (SELECT 1 FROM "ProjectModules" WHERE "ModuleName" = 'MyEvaluation') THEN
        INSERT INTO "ProjectModules" ("ModuleName", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('MyEvaluation', true, 'My Evaluations', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
    SELECT "Id" INTO module_id FROM "ProjectModules" WHERE "ModuleName" = 'MyEvaluation';
    IF NOT EXISTS (SELECT 1 FROM "ProjectSubModules" WHERE "SubModuleName" = 'MyEvaluationVoting' AND "ProjectModuleId" = module_id) THEN
        INSERT INTO "ProjectSubModules" ("SubModuleName", "ProjectModuleId", "Status", "Remarks", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
        VALUES ('MyEvaluationVoting', module_id, true, 'Evaluate', 'SiteMapSeed', now() AT TIME ZONE 'utc', 'SiteMapSeed', now() AT TIME ZONE 'utc', '');
    END IF;
END $$;
