-- ============================================================================
-- Teacher / Employee Evaluation - SQL SERVER (permissions)
-- Seven claim-based permissions under Administration > Evaluation, granted to every SuperAdmin.
-- Voting itself needs NO claim: any authenticated student/employee who is in a period's frozen
-- eligible-voter list may vote. The claims below gate only the authority (staff) screens/APIs.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Run AFTER Evaluation_SqlServer.sql.
-- Users must LOG OUT and back in (or wait up to 15 minutes) for new permissions to apply.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM [ProjectModules] WHERE [ModuleName] = N'Administration')
    INSERT INTO [ProjectModules] ([ModuleName], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Administration', 1, N'Admin', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Module_Administration INT = (SELECT [Id] FROM [ProjectModules] WHERE [ModuleName] = N'Administration');

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'Evaluation' AND [ProjectModuleId] = @Module_Administration)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Evaluation', @Module_Administration, 1, N'Evaluation', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Sub_Evaluation INT = (SELECT [Id] FROM [ProjectSubModules] WHERE [SubModuleName] = N'Evaluation' AND [ProjectModuleId] = @Module_Administration);

MERGE INTO [ClaimStores] AS tgt
USING (VALUES
    (N'View Evaluation', N'ViewEvaluationPolicy'),
    (N'Manage Evaluation Templates', N'ManageEvaluationTemplatesPolicy'),
    (N'Manage Evaluation Periods', N'ManageEvaluationPeriodsPolicy'),
    (N'Calculate Evaluation Results', N'CalculateEvaluationResultsPolicy'),
    (N'Approve Evaluation Results', N'ApproveEvaluationResultsPolicy'),
    (N'Publish Evaluation Results', N'PublishEvaluationResultsPolicy'),
    (N'View Evaluation Analytics', N'ViewEvaluationAnalyticsPolicy')
) AS src ([ClaimType], [ClaimValue])
ON tgt.[ClaimValue] = src.[ClaimValue] AND tgt.[ClaimType] = src.[ClaimType]
WHEN NOT MATCHED THEN
    INSERT ([ClaimType], [ClaimValue], [SubModuleId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (src.[ClaimType], src.[ClaimValue], @Sub_Evaluation, N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');

-- Grant all evaluation permissions to every SuperAdmin.
INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
SELECT ur.[UserId], p.[ClaimType], p.[ClaimValue]
FROM [AspNetUserRoles] ur
JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[NormalizedName] = N'SUPERADMIN'
CROSS JOIN (VALUES
    (N'View Evaluation', N'ViewEvaluationPolicy'),
    (N'Manage Evaluation Templates', N'ManageEvaluationTemplatesPolicy'),
    (N'Manage Evaluation Periods', N'ManageEvaluationPeriodsPolicy'),
    (N'Calculate Evaluation Results', N'CalculateEvaluationResultsPolicy'),
    (N'Approve Evaluation Results', N'ApproveEvaluationResultsPolicy'),
    (N'Publish Evaluation Results', N'PublishEvaluationResultsPolicy'),
    (N'View Evaluation Analytics', N'ViewEvaluationAnalyticsPolicy')) p([ClaimType], [ClaimValue])
WHERE NOT EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                  WHERE c.[UserId] = ur.[UserId] AND c.[ClaimType] = p.[ClaimType] AND c.[ClaimValue] = p.[ClaimValue]);

-- Standalone "My Evaluations" voter menu (its own top-level module; voting needs no claim, so there
-- are no ClaimStores rows here - the nav just needs the module/submodule to be present).
IF NOT EXISTS (SELECT 1 FROM [ProjectModules] WHERE [ModuleName] = N'MyEvaluation')
    INSERT INTO [ProjectModules] ([ModuleName], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'MyEvaluation', 1, N'My Evaluations', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
DECLARE @Module_MyEvaluation INT = (SELECT [Id] FROM [ProjectModules] WHERE [ModuleName] = N'MyEvaluation');

IF NOT EXISTS (SELECT 1 FROM [ProjectSubModules] WHERE [SubModuleName] = N'MyEvaluationVoting' AND [ProjectModuleId] = @Module_MyEvaluation)
    INSERT INTO [ProjectSubModules] ([SubModuleName], [ProjectModuleId], [Status], [Remarks], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'MyEvaluationVoting', @Module_MyEvaluation, 1, N'Evaluate', N'SiteMapSeed', SYSUTCDATETIME(), N'SiteMapSeed', SYSUTCDATETIME(), N'');
