-- ============================================================================
-- Missing permissions for the Page Permission list - POSTGRESQL (SchoolBD schools)
--
-- A school set up with Seed_AllMenus_SuperAdmin_PostgreSQL.sql gave its first admin 93
-- permissions that were never added to ClaimStores (the permission catalogue), so the
-- Page Permission tab of Administrations/UserProfile cannot show or grant them to anyone
-- else - e.g. "View Payment Receipt Report", needed to print a money receipt.
--
-- This adds those catalogue rows under the module / sub-module they belong to.
-- It grants nothing: no user's or role's access changes.
-- IDEMPOTENT and additive: a permission already in the catalogue (by ClaimValue) is skipped,
-- and one whose sub-module is missing in this school is skipped with a NOTICE.
--
--   sudo -u postgres psql -p 5433 -d sbd_<code> -v ON_ERROR_STOP=1 -f ClaimStores_MissingPermissions_PostgreSQL.sql
-- ============================================================================
DO $fix$
DECLARE
    n integer;
    r record;
BEGIN
    CREATE TEMP TABLE fix_claim (module text, sub text, claim_type text, claim_value text);
    INSERT INTO fix_claim VALUES
        ('Academics', 'Classroom', 'Create Question Bank', 'CreateQuestionBanksPolicy'),
        ('Academics', 'Classroom', 'Create Question Formation', 'CreateQuestionFormationPolicy'),
        ('Academics', 'Classroom', 'Edit Question Bank', 'EditQuestionBanksPolicy'),
        ('Academics', 'Classroom', 'Edit Question Formation', 'EditQuestionFormationPolicy'),
        ('Academics', 'Classroom', 'View All Question Bank', 'AllQuestionQuestionBanksPolicy'),
        ('Academics', 'Classroom', 'View Question Banks', 'IndexQuestionBanksPolicy'),
        ('Academics', 'Classroom', 'View Question Formation', 'IndexQuestionFormationPolicy'),
        ('Administration', 'AcademicSetup', 'Edit Chapter', 'CreateChaptersPolicy'),
        ('Administration', 'AcademicSetup', 'Update Optional Subject', 'SetOptionalSubjectSubjectEnrollmentPolicy'),
        ('Administration', 'AcademicSetup', 'View Chapter', 'ViewChaptersPolicy'),
        ('Administration', 'AcademicSetup', 'View Enrollment List', 'SubjectEnrollSubjectEnrollmentPolicy'),
        ('Administration', 'Evaluation', 'Approve Evaluation Results', 'ApproveEvaluationResultsPolicy'),
        ('Administration', 'Evaluation', 'Calculate Evaluation Results', 'CalculateEvaluationResultsPolicy'),
        ('Administration', 'Evaluation', 'Manage Evaluation Periods', 'ManageEvaluationPeriodsPolicy'),
        ('Administration', 'Evaluation', 'Publish Evaluation Results', 'PublishEvaluationResultsPolicy'),
        ('Administration', 'InstituteSetup', 'Create  Blood Groups', 'CreateBloodGroupsPolicy'),
        ('Administration', 'InstituteSetup', 'Create Districts', 'CreateDistrictsPolicy'),
        ('Administration', 'InstituteSetup', 'Create Divisions', 'CreateDivisionsPolicy'),
        ('Administration', 'InstituteSetup', 'Create Genders', 'CreateGendersPolicy'),
        ('Administration', 'InstituteSetup', 'Create Nationalities', 'CreateNationalitiesPolicy'),
        ('Administration', 'InstituteSetup', 'Create Religions', 'CreateReligionsPolicy'),
        ('Administration', 'InstituteSetup', 'Create Upazila', 'CreateUpazilasPolicy'),
        ('Administration', 'InstituteSetup', 'Delete Blood Groups', 'DeleteBloodGroupsPolicy'),
        ('Administration', 'InstituteSetup', 'Delete Districts', 'DeleteDistrictsPolicy'),
        ('Administration', 'InstituteSetup', 'Delete Divisions', 'DeleteDivisionsPolicy'),
        ('Administration', 'InstituteSetup', 'Delete Genders', 'DeleteGendersPolicy'),
        ('Administration', 'InstituteSetup', 'Delete Nationalities', 'DeleteNationalitiesPolicy'),
        ('Administration', 'InstituteSetup', 'Delete Religions', 'DeleteReligionsPolicy'),
        ('Administration', 'InstituteSetup', 'Delete Upazila', 'DeleteUpazilasPolicy'),
        ('Administration', 'InstituteSetup', 'Details Blood Groups', 'DetailsBloodGroupsPolicy'),
        ('Administration', 'InstituteSetup', 'Details Districts', 'DetailsDistrictsPolicy'),
        ('Administration', 'InstituteSetup', 'Details Divisions', 'DetailsDivisionsPolicy'),
        ('Administration', 'InstituteSetup', 'Details Genders', 'DetailsGendersPolicy'),
        ('Administration', 'InstituteSetup', 'Details Nationalities', 'DetailsNationalitiesPolicy'),
        ('Administration', 'InstituteSetup', 'Details Religions', 'DetailsReligionsPolicy'),
        ('Administration', 'InstituteSetup', 'Edit Blood Groups', 'EditBloodGroupsPolicy'),
        ('Administration', 'InstituteSetup', 'Edit Districts', 'EditDistrictsPolicy'),
        ('Administration', 'InstituteSetup', 'Edit Divisions', 'EditDivisionsPolicy'),
        ('Administration', 'InstituteSetup', 'Edit Genders', 'EditGendersPolicy'),
        ('Administration', 'InstituteSetup', 'Edit Nationalities', 'EditNationalitiesPolicy'),
        ('Administration', 'InstituteSetup', 'Edit Religions', 'EditReligionsPolicy'),
        ('Administration', 'InstituteSetup', 'Edit Upazila', 'EditUpazilasPolicy'),
        ('Administration', 'InstituteSetup', 'View Blood Groups', 'IndexBloodGroupsPolicy'),
        ('Administration', 'InstituteSetup', 'View Details Upazila', 'DetailsUpazilasPolicy'),
        ('Administration', 'InstituteSetup', 'View Districts', 'IndexDistrictsPolicy'),
        ('Administration', 'InstituteSetup', 'View Divisions', 'IndexDivisionsPolicy'),
        ('Administration', 'InstituteSetup', 'View Genders', 'IndexGendersPolicy'),
        ('Administration', 'InstituteSetup', 'View Nationalities', 'IndexNationalitiesPolicy'),
        ('Administration', 'InstituteSetup', 'View Religions', 'IndexReligionsPolicy'),
        ('Administration', 'InstituteSetup', 'View Upazilas', 'IndexUpazilasPolicy'),
        ('Administration', 'SecuritySetup', 'Add or Remove User From Role', 'AddOrRemoveUserAccountsPolicy'),
        ('Administration', 'SecuritySetup', 'Assign Roles', 'AssignRolesPolicy'),
        ('Administration', 'SecuritySetup', 'Create Roles', 'CreateRolesPolicy'),
        ('Administration', 'SecuritySetup', 'Create User Role', 'CreateRoleAccountsPolicy'),
        ('Administration', 'SecuritySetup', 'Delete User Account', 'DeleteUserAccountsPolicy'),
        ('Administration', 'SecuritySetup', 'Edit User Accounts', 'EditUserAccountsPolicy'),
        ('Administration', 'SecuritySetup', 'Edit User Role', 'EditRoleAccountsPolicy'),
        ('Administration', 'SecuritySetup', 'Register New User', 'RegisterAccountsPolicy'),
        ('Administration', 'SecuritySetup', 'View Roles', 'IndexRolesPolicy'),
        ('ApplicationSetup', 'ModuleHierarchy', 'Create Project Sub Modules', 'CreateProjectSubModulesPolicy'),
        ('ApplicationSetup', 'ModuleHierarchy', 'Delete Project Sub Modules', 'DeleteProjectSubModulesPolicy'),
        ('ApplicationSetup', 'ModuleHierarchy', 'Details Project Sub Modules', 'DetailsProjectSubModulesPolicy'),
        ('ApplicationSetup', 'ModuleHierarchy', 'Edit Project Sub Modules', 'EditProjectSubModulesPolicy'),
        ('ApplicationSetup', 'ModuleHierarchy', 'View Project Sub Modules', 'IndexProjectSubModulesPolicy'),
        ('Communication', 'Setup', 'Student-Wise SMS Service Setup', 'StudentWiseSMSServiceSetupPolicy'),
        ('Exam_Result', 'ExamReports', 'View Admit card Report', 'AdmitCardReportsPolicy'),
        ('Exam_Result', 'ExamReports', 'View Subject-Wise Marksheet Report', 'SubjectWiseMarkSheetReportsPolicy'),
        ('Finance', 'Accounts', 'Create Expense Types', 'CreateExpensTypesPolicy'),
        ('Finance', 'Accounts', 'Delete Expense Types', 'DeleteExpensTypesPolicy'),
        ('Finance', 'Accounts', 'Details Expense Types', 'DetailsExpensTypesPolicy'),
        ('Finance', 'Accounts', 'Edit Expense Types', 'EditExpensTypesPolicy'),
        ('Finance', 'Accounts', 'View Expense Types', 'IndexExpensTypesPolicy'),
        ('Finance', 'FinanceReports', 'View Payment Receipt Report', 'ReceiptPaymentReportsPolicy'),
        ('Finance', 'StudentFinance', 'Create Student Payment', 'CreateStudentPaymentsPolicy'),
        ('Finance', 'StudentFinance', 'Create Student Payment Details', 'CreateStudentPaymentDetailsPolicy'),
        ('Finance', 'StudentFinance', 'Delete Student Payment', 'DeleteStudentPaymentsPolicy'),
        ('Finance', 'StudentFinance', 'Delete Student Payment Details', 'DeleteStudentPaymentDetailsPolicy'),
        ('Finance', 'StudentFinance', 'Details Student Payment Details', 'DetailsStudentPaymentDetailsPolicy'),
        ('Finance', 'StudentFinance', 'Edit Student Payment', 'EditStudentPaymentsPolicy'),
        ('Finance', 'StudentFinance', 'Edit Student Payment Details', 'EditStudentPaymentDetailsPolicy'),
        ('Finance', 'StudentFinance', 'View Student Payment', 'IndexStudentPaymentsPolicy'),
        ('Finance', 'StudentFinance', 'View Student Payment Details', 'IndexStudentPaymentDetailsPolicy'),
        ('HR', 'Setup', 'Create Designation Types', 'CreateDesignationTypesPolicy'),
        ('HR', 'Setup', 'Create Employee Types', 'CreateEmpTypesPolicy'),
        ('HR', 'Setup', 'Delete Designation Types', 'DeleteDesignationTypesPolicy'),
        ('HR', 'Setup', 'Delete Employee Types', 'DeleteEmpTypesPolicy'),
        ('HR', 'Setup', 'Details Designation Types', 'DetailsDesignationTypesPolicy'),
        ('HR', 'Setup', 'Details Employee Types', 'DetailsEmpTypesPolicy'),
        ('HR', 'Setup', 'Edit Designation Types', 'EditDesignationTypesPolicy'),
        ('HR', 'Setup', 'Edit Employee Types', 'EditEmpTypesPolicy'),
        ('HR', 'Setup', 'View Designation Types', 'IndexDesignationTypesPolicy'),
        ('HR', 'Setup', 'View Employee Types', 'IndexEmpTypesPolicy'),
        ('StudentManagement', 'StudentReports', 'View Student List Report', 'StudentsReportsPolicy');

    INSERT INTO "ClaimStores" ("ClaimType", "ClaimValue", "SubModuleId", "CreatedBy", "CreatedAt", "EditedBy", "EditedAt", "MACAddress")
    SELECT c.claim_type, c.claim_value, ps."Id", 'PermissionFix', now() AT TIME ZONE 'utc', 'PermissionFix', now() AT TIME ZONE 'utc', ''
    FROM fix_claim c
    JOIN LATERAL (SELECT "Id" FROM "ProjectModules" WHERE "ModuleName" = c.module ORDER BY "Id" LIMIT 1) pm ON true
    JOIN LATERAL (SELECT "Id" FROM "ProjectSubModules" WHERE "SubModuleName" = c.sub AND "ProjectModuleId" = pm."Id" ORDER BY "Id" LIMIT 1) ps ON true
    WHERE NOT EXISTS (SELECT 1 FROM "ClaimStores" x WHERE x."ClaimValue" = c.claim_value);
    GET DIAGNOSTICS n = ROW_COUNT; RAISE NOTICE 'permissions added to the catalogue: %', n;

    FOR r IN
        SELECT c.* FROM fix_claim c
        WHERE NOT EXISTS (SELECT 1 FROM "ClaimStores" x WHERE x."ClaimValue" = c.claim_value)
    LOOP
        RAISE NOTICE 'skipped (no %/% sub-module here): %', r.module, r.sub, r.claim_type;
    END LOOP;

    DROP TABLE pg_temp.fix_claim;
END $fix$;
