# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**EIMS** (Education Institute Management System) is a comprehensive school/institute management system built with ASP.NET Core 8.0 MVC, managing student records, academics, employee data, financial transactions, and attendance tracking.

## Tech Stack

- **Framework**: ASP.NET Core 8.0 MVC with Razor Views
- **Language**: C# / .NET 8.0
- **ORM**: Entity Framework Core 7.0.11 on .NET 8 (SDK pinned to 8.0.415 in `global.json`) — the version skew is intentional; don't upgrade EF on its own
- **Database**: PostgreSQL or MS SQL Server — provider chosen at runtime via the `DatabaseProvider` setting in `SMS_App/appsettings.json` (currently `"SqlServer"`; deployed instances often flip this to `"PostgreSQL"`)
- **Auth**: ASP.NET Core Identity with claim-based authorization policies
- **Background Jobs**: Hangfire (disabled by default; storage matches the active DB provider)
- **Logging**: Serilog
- **Mapping**: AutoMapper 15.1.1
- **PDF Reports**: QuestPDF (Community license) — builder classes in `SMS_App/Utilities/Reports/`
- **Real-time**: SignalR — `NotificationHub` at `/hubs/notifications` pushes in-app notifications to per-user groups
- **External**: GreenWeb SMS API, SMTP email

## Build & Run Commands

Paths below use `/`; on Windows PowerShell swap in `\`.

```bash
# Build entire solution
dotnet build

# Run application (default: https://localhost:5001)
dotnet run --project SMS_App/SMS_App.csproj

# EF Core migrations — run from the SMS.DB directory (DesignTimeDbContextFactory lives there
# and reads DatabaseProvider + connection string from ../SMS_App/appsettings.json)
dotnet ef database update
```

**Tests**: `SMS.Tests/` (xUnit, in the solution, references `SMS_App` directly) is organised by feature folder (MultiTenancy, Attendance, ClassTeachers, Holidays, StudentPayments, Students, Reports, Localization, Accounts, …). Run `dotnet test SMS.Tests/SMS.Tests.csproj`, or a single class/test with `--filter "FullyQualifiedName~TenantIsolationTests"`. They need no real database: rule/manager tests build `ApplicationDbContext` on EF `UseInMemoryDatabase` (InMemory 7.0.11, matching the EF skew), and `SMS.Tests/MultiTenancy/TestPlatform.cs` provides an in-memory `FakePlatformRepository` (e.g. `TwoSchools()`). InMemory doesn't enforce filtered unique indexes or real transactions, so those guarantees still need checking against a real DB. CI neither runs nor publishes the tests (it publishes only `SMS_App.csproj`), so run them locally before pushing. Features outside those folders have no tests: verify them by building and running the app.

The SQL Server migration history lives in `SMS.DB/Migrations_SqlServer/`. The PostgreSQL
database is provisioned from a dump (see `Resources/docker/setup-eims-postgres.ps1`), not from
code-first migrations. `DesignTimeDbContextFactory` picks the provider and decrypts/loads the
connection string the same way `Program.cs` does.

At runtime, startup does **not** apply EF migrations: `Program.cs` runs `CanConnectAsync()` →
`EnsureCreatedAsync()` → `SchemaBootstrapper.ApplyAsync()` → `DbSeeder.SeedAsync()` (single-tenant
only). On a fresh DB the schema is created from the current EF model (not the migration files), so a
running app can diverge from the migration history. Use `dotnet ef database update` to apply
migrations against an existing SqlServer DB.

`SchemaBootstrapper` (`SMS_App/Configurations/SchemaBootstrapper.cs`) self-applies a **curated list
of idempotent scripts** (embedded from `Resources/sql/`, per provider) on every boot — this is how
new feature tables/permissions reach an *already-existing* instance's DB automatically on deploy,
since `EnsureCreatedAsync` only builds a brand-new database. Add a script to its list **only if it is
re-runnable** (`CREATE … IF NOT EXISTS` / `WHERE NOT EXISTS`); failures are logged, never fatal.

CI never applies schema changes, and `dotnet ef migrations add` can't currently scaffold (the
migration history was squashed, so the model differ is out of step). New tables therefore ship as
idempotent per-provider scripts in `Resources/sql/` (e.g. `UserNotifications_*`, `OnlineAdmission_*`);
either add them to `SchemaBootstrapper` for auto-apply, or run them by hand on each instance before deploying. To get exact DDL, build a throwaway console
that references `SMS.DB`, constructs `ApplicationDbContext` with `UseSqlServer`/`UseNpgsql` and a
dummy connection string, and prints `Database.GenerateCreateScript()` (no DB connection needed).
Keep SQL Server scripts to a single batch with no `GO`, since shared-hosting consoles reject it.
New menu items also need `ProjectModules`/`ProjectSubModules`/`ClaimStores` rows (see
`Seed_Modules_SubModules_ClaimStores_FromSiteMap.sql`) or the nav hides them.

## Architecture — 6-Layer Dependency Chain

```
SMS_App          → Presentation (Controllers, Views, ViewModels)
SMS.BLL          → Business Logic (Manager classes)
SMS.DAL          → Data Access (Repository pattern)
SMS.DB           → EF Core DbContext + Migrations
SMS.Entities     → Domain models, enums, ViewModels (no logic)
SMS.Frameworks   → Shared utilities, tag helpers, encryption
```

**Strict rule**: Dependencies flow downward only. Controllers → Managers → Repositories. Never skip layers; controllers must never call repositories directly.

## Key Architectural Patterns

### Repository Pattern
- All repositories inherit `Repository<T>` (`SMS.DAL/Repositories/Base/Repository.cs`), which implements `IRepository<T>` (`SMS.DAL/Contracts/Base/`)
- Interfaces live in `SMS.DAL/Contracts/`, implementations in `SMS.DAL/Repositories/`
- Standard async CRUD: `GetByIdAsync()`, `GetAllAsync()`, `AddAsync()`, `UpdateAsync()`, `RemoveAsync()`
- The base `Add/Update/Remove` methods each call `SaveChangesAsync()`, and they **catch exceptions and return `false`** (logging only to `Console`). A `false` result can hide the real EF error — reproduce it in a custom repository method or check the console when debugging. `UpdateAsync` marks the whole entity `Modified` rather than relying on change tracking.
- `SMS.BLL/Managers/Base/Manager.cs` is the equivalent base for managers.

### Manager Pattern (Business Logic)
- All business logic in Manager classes under `SMS.BLL/Managers/`
- Interfaces in `SMS.BLL/Contracts/`
- Managers inject repositories; controllers inject managers only
- All manager/repository DI registrations live in `SMS_App/Configurations/DependencyInjectionConfiguration.cs` (`Addservices()`), not in `Program.cs`

### Claim-Based Authorization (Not Role-Based)
- All authorization uses policies defined in `SMS_App/Configurations/AuthorizationPolicies.cs`
- Decorate actions with `[Authorize(Policy = "[EntityName]Policy")]`
- Policy name and claim string are different things: e.g. policy `IndexAcademicClassesPolicy` requires claim `"View Academic Class"`. Policy names contain historical typos (e.g. `CraeteAcademicExamTypePolicy`) that controllers and `SiteMap.Config` reference verbatim — grep before renaming.
- Claims stored in `ClaimStores` entity and assigned via roles
- Permission claims are **not** in the login cookie: `AppClaimsPrincipalFactory` keeps it to id/name/roles/stamp and `PermissionClaimsTransformation` reloads permissions per request (memory-cached). ~250 claims in the cookie overflow IIS header limits (HTTP 400), so don't put them back.
- Global auth filter in `Program.cs` requires authenticated user for all routes
- The sidebar/nav is data-driven from `SMS_App/SiteMap.Config` (loaded as a singleton `SiteMap`). Each `<item>` names a `Controller`, `Action`, and the policy in `Claim=`; a new screen isn't reachable from the menu until it has an entry there.

### ZKTeco Attendance Machines
`Controllers/IClockController.cs` serves the `/iclock/*` ADMS push endpoints that terminal firmware has hard-coded, so those routes can't be renamed or moved into an area. It is `[AllowAnonymous]` and trusts only a registered device serial (`SN`); responses must stay plain text. Direct-socket device access lives in `SMS.BLL/ZKTeco/ZkClient.cs`.

### Multi-Tenancy (database per school, opt-in)
`MultiTenancy:Enabled=true` turns one deployment into the SchoolBD platform; off (default) = the old one-school behaviour on `DefaultConnection`, which all current instances use. Design: `docs/MULTI_TENANT_ARCHITECTURE.md`.
- The school comes **only** from the Host header matched against `SchoolBD_PlatformDB` (`TenantResolutionMiddleware` → `ITenantCatalog`). Never read a tenant from query/headers/cookies, and never enable `ForwardedHeaders.XForwardedHost`.
- `ApplicationDbContext` is scoped and built from `ITenantContext.Current` per scope (`SMS_App/MultiTenancy/TenancyServiceCollectionExtensions.cs`); no pooling. Code outside a request (jobs, CLI) must call `ITenantContext.Set(tenant)` in its own scope first.
- Anything cached, grouped or stored per school must include the tenant: use `tenant.Scoped(key)` / `TenantInfo.Key`. Uploaded files go through `ITenantFileStorage.WebRootPath` / `PrivatePath(...)`, **not** `IWebHostEnvironment.WebRootPath` (that is only for shipped assets such as `Reports/*.rdlc`).
- Logins carry the `schoolbd_tenant` claim (`TenantClaims`); any new auth scheme must add and validate it.
- `GlobalUI` is per-request now (backed by `HttpContext.Items`); keep using it as before.
- Onboarding is the `platform` CLI (`dotnet SMS_App.dll platform help`); the registry schema is `Resources/sql/Platform_{SqlServer,PostgreSQL}.sql`. The platform runs on its own VPS (Singapore) as a systemd service (`schoolbd-platform`, port 5100, secrets in `/etc/schoolbd/platform.env`, PostgreSQL 16 on port 5433), installed by `Resources/deployment/multitenant/install-platform.sh`; `new-school.sh <code> "<name>" <admin-email>` provisions a school (PG role + DB, registry row, `<code>.schoolbd.net`). `deploy.yml` updates it as part of the `SchoolBD` deploy: `eims-deploy.sh` builds on the build VPS (the runner's box), then, because the `SchoolBD` environment sets `PLATFORM_SSH_HOST/USER/KEY`, the runner copies `/var/www/eims-deploy/publish` to the platform server, runs `install-platform.sh` there and checks its `/build-info` (without those secrets it installs on the build VPS itself). The build VPS's single-school service (`eims-noble`) is retired (disabled), so `eims-deploy.sh` only builds there. schoolbd.hekzor.com is now the platform school `academy` (custom domain) and also serves the Android APK channel (`/android-updates/`, uploaded by user `apkdeploy`). `/health` and `/build-info` are answered before tenancy/auth in `Program.cs`.
- Not supported yet in multi-tenant mode: Hangfire (forced off), ZKTeco devices addressed by IP, central identity.

### Attendance data
Attendance is the punch table `Tran_MachineRawPunch`: present = at least one punch that day, absent = none (absence is never stored). `ISManual` is `'N'` for machine punches and `'Y'` for staff-entered ones; `CardNo` is the PIN, matched to a student only through `AttendancePinMatcher` (MachineUserId, then UniqueId, then roll). Punch times are institute wall-clock time; use `InstituteClock.Now()` for "today", not `DateTime.Now` (the Linux VPS runs on UTC).
- `ClassAttendanceController` (`/ClassAttendance`, menu Attendance > Manage) takes a whole class / section for today only. Its rules live in `SMS.BLL/Managers/ClassAttendance/ClassAttendanceRules.cs`: machine punches are read-only, a student keeps at most one manual punch per day, "absent" deletes only today's manual punch, and the day always comes from the server clock (a posted date must equal it). Saves run in a serializable transaction via `IAttendanceMachineRepository.ExecuteInTransactionAsync`. Access comes from `IClassTeacherAccess` (below), checked on every action: `CreateAttendanceMachinesPolicy` holders get every class; class teachers get only their current class / section, and can save only when their assignment allows it. Earlier days are view-only.

### Class teachers
`ClassTeacherAssignments` holds time-bound periods (class, nullable section = whole class, employee, `CanManageAttendance`, `StartDate`/`EndDate`, `EndReason`). Rules live in `SMS.BLL/Managers/ClassTeachers/ClassTeacherManager.cs`: rows are closed, never edited or deleted; replacing the teacher or toggling the attendance permission closes the current row and opens a new one; a class has either a whole-class teacher or section teachers, never both; one current row per class / section, backed by two filtered unique indexes (`UX_ClassTeacherAssignments_Current*`, double-quoted filter so it works on both providers) and a serializable transaction. Close and insert are saved separately so the index never sees two current rows.
- Admin screens: `ClassTeachersController` (`IndexClassTeachersPolicy` view/history, `ManageClassTeachersPolicy` assign/replace/remove). Only logins in the `Teacher` role (UserType `'e'`, ReferenceId = Employee.Id) can be chosen.
- `SMS_App/Utilities/ClassTeachers/ClassTeacherAccess.cs` reads assignments from the DB per request (never from the 15-minute permission cache), so a change applies on the next click. It swallows a missing-table error so a school without the schema script still works.
- `My Classes` (Attendance > Manage) has no permission: `NavigationViewComponent` adds the virtual menu claim `ClassTeacherAccess` for anyone with a current assignment.
- Schema + permissions ship as `Resources/sql/ClassTeachers_{SqlServer,PostgreSQL}.sql`. SQL Server sessions writing to this table need `QUOTED_IDENTIFIER ON` (filtered indexes); the app's connections have it, `sqlcmd` needs `-I`.

### Student promotion
`StudentPromotionsController` (Students › Records › Promotion; `ViewStudentPromotionsPolicy` / `PromoteStudentsPolicy`) moves a session/class into a new session: per student Promote / Keep in class / Left (deactivates, `StudentActivateHist` "Leave") / Not now. Rules: `SMS.BLL/Managers/StudentPromotion/StudentPromotionRules.cs`. A class roll is session year (2 digits) + class serial (2) + roll (3), so every move gives a new `ClassRoll`; the 3-digit part is kept unless staff change it, and a roll already owned in the target class refuses the whole save (one serializable transaction via `IStudentPromotionRepository.ExecuteInTransactionAsync`). `UniqueId` (login, attendance PIN) never changes. Each move writes one `StudentClassHistory` row per student and source session (unique index `UX_StudentClassHistories_StudentSession`), shown on the student's Details page through `StudentClassHistoryViewComponent`. Schema + permissions: `Resources/sql/StudentClassHistory_*.sql`, `StudentPromotion_Claims_*.sql`, auto-applied. The unused `SMS.Entities/StudentHub.cs` is not this.

### English / Bangla (localization)
Each user picks the screen language (English default, বাংলা) with the switcher in every layout and on the login page; `LanguageController.Set` stores it in the `.SchoolBD.Language` cookie. Setup is `SMS_App/Localization/` (`AddAppLocalization` / `UseAppLocalization` in `Program.cs`).
- **Only the UI culture changes.** The formatting culture stays the server's own (`AppLanguages.BuildOptions`), so dates, numbers and model binding behave exactly as before; don't add other cultures to `SupportedCultures`.
- Views have `IStringLocalizer<SharedResource> L` (from `Views/_ViewImports.cshtml`). Write new screen text as `@L["English text"]`, and `@L.T(value)` for a value that may be empty (menu labels, page titles). Keys are the English text; add the Bangla to `SMS_App/Resources/SharedResource.bn.resx`. A missing entry just shows the English.
- `[Display(Name)]`, `ErrorMessage`, default validation messages, model-binding messages and bare property names (for fields with no `[Display]`) are translated through the same table.
- Never translate text that is posted or saved: `<option>` without a `value`, named submit buttons (`GradingTable/Delete` checks `dVal == "Delete"`), and the option text the exam pages read with `.text()` to build exam names. Those stay English on purpose.
- `BanglaLocalizationTests` fails if a `SiteMap.Config` menu label has no Bangla entry, or a translation adds a `{n}` placeholder the English lacks.
- The institute name on screen comes from `InstituteDisplayName.For(institute)` (`Institute.NameBangla` for Bangla users when set, else `Name`); the layouts put it in `GlobalUI.InstituteName`. SMS, PDF reports and the mobile API keep `Institute.Name`. Column ships as `Resources/sql/Institute_NameBangla_*.sql` (auto-applied).
- PDF reports: the Admit Card and Seat Plan have their own English/Bangla choice (`lang=bn` on `Reports/AdmitCardExport` / `SeatPlanExport`; wording in `Utilities/Reports/AdmitCardText.cs`, which is independent of the UI language). Bangla in any QuestPDF report needs the embedded Noto Sans Bengali font: `ReportFonts.EnsureRegistered()` (called in `Program.cs`) and `FontFamily(ReportFonts.Bangla, ReportFonts.Latin)`; servers have no Bangla font of their own.
- Not translated yet: messages set in controllers (`TempData`), text built in JavaScript, other QuestPDF reports, the Identity default UI pages, and the mobile API.

### Real-Time Notifications (SignalR)
In-app notifications are split deliberately across layers because Identity and the hub are presentation concerns:
- `UserNotificationManager` (BLL) **only persists** `UserNotification` rows — it does not resolve recipients or push.
- `SMS_App/Utilities/Notifications/NotificationService.cs` (presentation) is the orchestrator: it resolves recipients (e.g. all `SuperAdmin`s via `UserManager`), calls the manager to persist, then pushes over SignalR. **Persist first, push best-effort** — a stored row is the guaranteed floor; the live push is a bonus and its failure is swallowed/logged, never fatal.
- The hub is `SMS_App/Hubs/NotificationHub.cs`, mapped at `/hubs/notifications` in `Program.cs` (`AddSignalR()` + `MapHub`). It is receive-only (no hub methods); each connection joins a per-user group `NotificationHub.GroupFor(tenant, userId)` (`t:{school}:user:{id}`) so pushes target a user across all their tabs/devices, within their school.
- Client script: `SMS_App/wwwroot/js/notifications.js`; vendored lib under `wwwroot/lib/signalr/`.
- `INotificationService` is registered in `DependencyInjectionConfiguration.cs` alongside the manager/repository, not in `Program.cs`.
- **Naming trap**: `SMS.Entities/StudentHub.cs` is a domain entity (student enrollment), unrelated to SignalR.

### Mobile Push Notifications (Firebase / FCM)
SignalR covers the web; the Flutter app is reached via Firebase Cloud Messaging. All pieces live in `SMS_App/Utilities/Notifications/`:
- `FirebasePushSender` (singleton, `IFirebasePushSender`) calls the FCM HTTP v1 API, minting an OAuth token from a Google service account (JWT → `oauth2.googleapis.com`, cached ~55 min). Configured from the `Firebase` section (`Enabled`, `ProjectId`, and the service account via `ServiceAccountJson` / `ServiceAccountJsonBase64` / `ServiceAccountPath`, or the `GOOGLE_APPLICATION_CREDENTIALS` env var). **Disabled by default** — there is no `Firebase` section in `appsettings.json`, so `IsConfigured` is false and sends no-op until an instance opts in (like the connection string / JWT key, this is per-instance secret config).
- `AttendancePushNotifier` (`IAttendancePushNotifier`) is the one caller today: `IClockController` invokes `NotifyBatchAsync(result.SavedPunches)` best-effort after saving ZKTeco punches, alongside `AttendanceSmsNotifier`. It pushes **only the student's first punch of the current day**, and only within the institute's open window (`StartingTime`−1h .. `ClosingTime`+1h). Batches over 10 punches are skipped as offline replay, not live traffic.
- Same **persist-first, push best-effort** rule as SignalR: it writes a `UserNotification` row via `UserNotificationManager`, *then* pushes to every active device token. FCM `404 NOT_FOUND` on a token auto-unregisters it.
- `PushSendGate.TryClaim(studentId, date, tenantKey)` is an in-process, tenant-scoped, 5-minute dedupe so concurrent punches don't double-notify. It's per-process state, not shared across instances.
- Device tokens live in the `MobileDeviceTokens` table (`IMobileDeviceTokenManager`; schema scripts `Resources/sql/MobileDeviceTokens_{SqlServer,PostgreSQL}.sql`). The app registers/unregisters them via `Areas/API/Controllers/DevicesController.cs` (`/API/Devices/register` requires bearer; `/unregister` is `[AllowAnonymous]` so a logged-out app can still detach).

### Online Admission
- Public pages `AdmissionController` (`/Admission`), guardian portal `AdmissionPortalController`, staff `AdmissionSetup` / `AdmissionApplications` / `AdmissionPayments`. Business rules live in `SMS.BLL/Managers/OnlineAdmission/` (`AdmissionRules` holds the pure ones).
- Guardians are **not** Identity users: `AdmissionGuardianAccount` + its own cookie scheme (`GuardianPortalAuth`). Portal controllers derive from `GuardianPortalControllerBase` (`[AllowAnonymous]` + its own guardian check); mark open actions `[GuardianAnonymous]`.
- Uploads are private under `App_Data/AdmissionFiles/{applicationId}/` (`AdmissionFileStore`) and only streamed by actions that check ownership/permission. Never move them under `wwwroot`.
- Workflow changes go through `IAdmissionRepository.ExecuteInTransactionAsync` (EF retry-on-failure is on, so bare `BeginTransaction` throws). Every state change writes an `AdmissionApplicationHistory` row.
- Schema ships as `Resources/sql/OnlineAdmission_{SqlServer,PostgreSQL}.sql` (generated from the EF model); permissions as `OnlineAdmission_Claims_*.sql`. Change the entity config and regenerate both scripts together.

### Accounts & Expenses (Finance)
- Finance › Accounts (`AccountHeadsController` chart + settings, `VouchersController`, `LedgerController`, `TrialBalanceController`) and Finance › Expenses (`ExpensesController`, `ExpensTypesController` — the misspelt route/policy names are historical) all go through `IAccountingManager` (`SMS.BLL/Managers/Accounting/`); `AccountingRules` holds the pure rules (balanced vouchers, numbering `RV/PV/JV/CV-yyyy-00001`, normal sides). Tests: `SMS.Tests/Accounting/`.
- Double-entry, cash basis. Balances are signed debit-positive; an account's `OpeningBalance` is typed on its normal side. Vouchers are never deleted, only cancelled (`IsCancelled`, ignored by ledger/trial balance).
- Non-manual vouchers belong to their source (`Source` + `SourceId`, unique via `UX_Vouchers_Source`): an expense saves together with its payment voucher; **fee payments** are posted by `SyncFeeCollectionsAsync` — idempotent, a no-op until `AccountingSettings.StartDate` is set, called best-effort after each `StudentPayments` save/edit/delete and in full when Vouchers/Ledger/Trial Balance/Chart open. Never let posting fail a payment.
- Schema + starter chart/expense types: `Resources/sql/Accounting_*.sql`, permissions `Accounting_Claims_*.sql`, both auto-applied by `SchemaBootstrapper`.

### Donations
- Finance › Donations: `DonationsController` (record / edit / cancel / money receipt), `DonorsController` (profile with history), `DonationFundsController` ("Donation Setup": funds such as General / Zakat, each booked to an income account; none chosen = one of the same name is created). Policies `IndexDonationsPolicy`, `CreateDonationsPolicy`, `EditDonationsPolicy`, `CancelDonationsPolicy`, `IndexDonorsPolicy`, `ManageDonorsPolicy`, `ManageDonationFundsPolicy`.
- `IDonationManager` is implemented by the same `AccountingManager` (partial `AccountingManager.Donations.cs`, repository partial `AccountingRepository.Donations.cs`), so a donation and its Receipt voucher (`VoucherSource.Donation`, debit the cash / bank it went into, credit the fund's income account) save in one transaction. Pure rules: `DonationRules` (donor `D-00001`, receipt `DON-yyyy-00001`). Tests: `SMS.Tests/Accounting/DonationTests.cs`.
- A first-time donor can be added in the same save as the donation. Donations are never deleted: cancelling keeps the receipt number used and cancels the voucher. `Donor.PriorDonations` (what an existing donor gave before the software) is shown on the profile only and never posted.
- Schema + starter "General Donation" fund: `Resources/sql/Donations_*.sql`, permissions `Donations_Claims_*.sql`, both auto-applied by `SchemaBootstrapper`.

### Inventory
- Screens: `InventorySetup` (feature switches, stores, categories, units), `InventoryItems`, `InventorySuppliers`, `InventoryEntries` (purchases, issues, transfers, damage & wastage, adjustments/opening stock, supplier payments), `InventoryStock` (stock on hand, item ledger), `InventoryReports`. All go through `IInventoryManager` (`SMS.BLL/Managers/Inventory/`); `InventoryRules` holds the pure rules. Tests: `SMS.Tests/Inventory/`.
- Stock is the sum of append-only `InventoryMovements` (signed quantity and value, moving average cost); it can never go below zero per store. Documents are never edited or deleted: cancelling writes reversing movements (refused when the stock has already been used) and cancels the voucher.
- Damage entries are `Pending` (no movement) until approved when `DamageRequiresApproval` is on. Money paid (purchases, supplier payments) posts best-effort via `IAccountingManager.PostSourcePaymentAsync` (`VoucherSource.InventoryPurchase/InventorySupplierPayment`), never failing the entry.
- Switched-off features vanish from the menu through virtual claims (`*Menu`, `Utilities/Inventory/InventoryMenuClaims`). Who may record/see which entry type lives in `InventoryAccess` (web and mobile API share it). Manager messages are English templates with `{n}` placeholders (`InventoryResult.ErrorArgs`), translated in `InventoryControllerBase.Text`. Attachments are private (`InventoryFileStore`, `PrivatePath("InventoryFiles")`).
- Schema + seeds: `Resources/sql/Inventory_*.sql`, permissions `Inventory_Claims_*.sql`, both auto-applied by `SchemaBootstrapper`.

### Two-step sign-in (authenticator app)
- Identity's own TOTP support: each user's key and recovery codes are `AspNetUserTokens` rows, the switch is `AspNetUsers.TwoFactorEnabled`. The school's rule is one `TwoFactorSettings` row (`Mode` Off / Optional / Required + `RequiredRoles`, `AllowRememberDevice`, `AllowPasswordReset`), edited at `TwoFactorSettingsController` (`ManageTwoFactorPolicy`), cached 1 min per tenant (`TwoFactorSettingsCache`). Pure rules: `SMS.BLL/Managers/TwoFactor/TwoFactorRules.cs`. Tests: `SMS.Tests/Security/TwoFactorTests.cs`.
- `AppSignInManager` applies the setting: Off bypasses the code even for users with an app; "remember this device" counts only while allowed. **It must be registered after `AddDefaultUI()`** (which re-registers the plain `SignInManager`; `SignInManagerRegistrationTests` guards it).
- Identity changes token rows in place, which the global NoTracking would silently drop: `AppUserStore` loads them tracked. Keep it, or used recovery codes / new keys are never saved.
- Web: `AccountsController.Login` sends `RequiresTwoFactor` to `TwoFactorController.Verify` and a required role without an app to `Setup`; `TwoFactorEnrollmentFilter` (global MVC filter) keeps such users on the setup page (skips `[AllowAnonymous]`, impersonation, bearer). Mobile: `/API/Auth/login` takes an optional `code` and answers `requiresTwoFactor` / `twoFactorSetupRequired`. Identity's built-in 2FA pages redirect to `/TwoFactor` (`TwoFactorPageGuard`). The two Identity 2FA cookies carry the tenant claim (Program.cs `PostConfigure`).
- After anything that calls `RefreshSignInAsync`, redirect: the refreshed principal on the same request has no permission claims, so a view rendered there shows an empty menu.
- Schema + permission: `Resources/sql/TwoFactor_*.sql`, `TwoFactor_Claims_*.sql`, auto-applied by `SchemaBootstrapper`.

### Identity documents (private files)
NID scans and birth certificates are never served by URL. Parents' NIDs and new birth certificates live in the school's private `StudentNid` folder (`StudentNidFileStore`), employees' NIDs in `EmployeeNid` (`EmployeeNidFileStore`); they open only through `StudentsController.ParentNid`/`BirthCertificate` and `EmployeesController.NidCard`, which check permission. Older files still in `Images/Employee/NID/` and `Images/Student/S_DOB_*`/`S_ddMMyyyy_*` are read through `OpenAny`, and their direct URLs are refused by `Utilities/Security/PrivateUploadsGuard` (before the static file servers). Put any new identity document in a private store, never under `Images/`.

### Signatures (admit cards, mark sheets)
`ReportSignaturesController` (Admin › Institute › Signatures; `ViewReportSignaturesPolicy` / `ManageReportSignaturesPolicy`) manages `ReportSignature` rows: document (`SignatureDocument`: AdmitCard, MarkSheet), title, optional signer name, image, active. One active per document: `ReportSignatureRepository.SaveAsync` switches the others off in the same save. Images are private (`Utilities/Reports/SignatureFileStore`, `PrivatePath("Signatures")`) and open only through `ReportSignaturesController.Image`. Reports get the block from `SignatureFileStore.ForDocumentAsync`, which falls back to the older `Images/Institute/signature.jpg` and the default title when none is active (or the table is missing). Schema + permissions: `Resources/sql/ReportSignatures_*.sql`, auto-applied by `SchemaBootstrapper`.

### Country Access (geo restriction)
- Per-school setting (`GeoRestrictionSettings`, one row, off by default) edited at `CountryAccessController` (`ManageCountryAccessPolicy`). `GeoRestrictionRules.Decide` holds the pure rules: home countries full access (sign-in 20/min/IP), abroad list full access (sign-in `AbroadSignInLimit` per 15 min/IP), other countries blocked everywhere or only at sign-in; private and always-allowed IPs are never refused. Tests: `SMS.Tests/Security/`.
- `GeoRestrictionMiddleware` runs after `UseRouting` (needs endpoint metadata). **Mark every new sign-in / password / OTP POST with `[SignInEndpoint]`** (that is what gets throttled and what "block sign-in only" refuses) and machine endpoints with `[GeoExempt]` (`IClockController`, `API_AttendanceController` have it). Settings are cached 1 min per tenant (`GeoRestrictionSettingsCache`); refusals go to the in-memory `GeoBlockLog`, throttle counts to `SignInThrottle` (per process).
- Client IP: `ClientIpResolver` trusts `CF-Connecting-IP` only from Cloudflare ranges, otherwise `RemoteIpAddress` (after `UseForwardedHeaders`, loopback only).
- Country data: DB-IP Lite `.mmdb` in `App_Data/GeoData/` (read with MaxMind.Db), downloaded/refreshed by `GeoDatabaseUpdater` (start + daily, replaced when older than 35 days). Licence CC BY 4.0: keep the "IP Geolocation by DB-IP" link on the screen. Until the file loads, nobody is refused (fail open); a settings read error also fails open.
- Config: `GeoRestriction:ForceOff=true` is the break-glass (check skipped, settings kept); `GeoRestriction:AutoUpdate=false` stops downloads (servers without internet).
- Schema + permission: `Resources/sql/GeoRestriction_*.sql`, `GeoRestriction_Claims_*.sql`, auto-applied by `SchemaBootstrapper`.

### AutoMapper
- Profiles configured in `SMS_App/Utilities/AutoMapperConfiguration/AutoMapperProfile.cs`
- Injected as `IMapper` into managers and controllers

### Areas
Four areas: `API`, `Identity`, `SMSAPP`, `Student` — routed as `{area:exists}/{controller=Home}/{action=Index}/{id?}`

### Mobile API (JWT bearer)
The `API` area serves the SchoolBD Flutter app over JWT bearer auth, **alongside** the cookie-based
web app (default scheme stays the cookie). Key pieces:
- Request/response DTOs live in `Areas/API/Models/` (`AuthModels`, `StudentModels`, `EmployeeModels`,
  `AcademicsModels`, `StudentDirectoryModels`, `InstituteModels`), not in `SMS.Entities`. The API
  shapes its own JSON so entity changes don't silently reshape the mobile contract.
- `Areas/API/Controllers/AuthController.cs` — `/API/Auth/login|refresh|me|logout` plus
  `forgot-password|reset-password`. Validates via `SignInManager.CheckPasswordSignInAsync`; issues
  tokens from `Utilities/Jwt/JwtTokenService.cs`. `login`, `forgot-password` and `reset-password`
  carry `[EnableRateLimiting(MobileApiRateLimits.Login)]` (20/min/IP, defined in
  `Utilities/Jwt/MobileApiRateLimits.cs`, configured in Program.cs) to cap password/roll guessing.
- **Access tokens stay slim** (id, name, roles, security stamp). Permission claims are NOT baked in —
  the JWT `OnTokenValidated` event (Program.cs) re-runs `PermissionClaimsTransformation`, so bearer
  requests get the same ~250-claim set per request without overflowing proxy header limits (same
  reason they're kept out of the cookie). Don't put permissions in the token.
- **Refresh is stateless + security-stamp-checked** (no token table): a password/stamp change
  invalidates outstanding refresh tokens.
- The global auth filter (Program.cs `AddMvc`) accepts BOTH `IdentityConstants.ApplicationScheme`
  and `JwtBearerDefaults.AuthenticationScheme`, so bearer calls aren't blocked by the site-wide
  "must be authenticated" policy. API controllers add `[Authorize(AuthenticationSchemes = "Bearer")]`.
- `Areas/API/Controllers/StudentController.cs` — **student** self-service (`/API/Student/profile`,
  `dashboard`, `dashboard-content`, `attendance`, `payments`, `results`, `academics`, `documents`,
  `notices`, `notices/{id}/read`), each scoped to the signed-in student and reusing the same managers
  as the web student dashboard. Note the `using StudentEntity = SMS.Entities.Student;` alias — bare
  `Student` binds to the sibling `Areas.Student` namespace.
- **Naming trap**: `StudentController` (singular, above) is student self-service; the sibling
  `StudentsController` (plural, `/API/Students`) is the **staff** student directory (list/filters/
  detail), gated by both `[Authorize(Roles = "SuperAdmin,Admin,Teacher")]` and the same
  `IndexStudentsPolicy`/`DetailsStudentsPolicy` claims the web screens use. Staff endpoints stack
  the claim policy on top of bearer auth; student/employee self-service endpoints rely on the
  signed-in identity alone.
- `Areas/API/Controllers/EmployeeController.cs` (`/API/Employee/dashboard`) — staff self-service
  identity, counts and structured employee presence.
- `Areas/API/Controllers/AcademicsController.cs` (`/API/Academics/classes`, `classes/{id}`,
  `grading`) — staff academics reference data.
- `Areas/API/Controllers/InventoryController.cs` (`/API/Inventory/summary|lookups|stock|items/{id}/ledger|
  entries|entries/{id}|entries/{id}/attachments/{fileId}|my-issues`, POST `entries` (JSON, or multipart
  with the JSON in `entry` + files in `attachments`) and `entries/{id}/approve|reject|cancel`) — the
  mobile Inventory. Permission and feature-switch checks come from `Utilities/Inventory/InventoryAccess`,
  shared with the web `InventoryEntriesController`, so the app never allows more than the website;
  `my-issues` is employee self-service. Messages follow the `.SchoolBD.Language` cookie.
- `Areas/API/Controllers/InstituteController.cs` (`/API/Institute/profile`) — `[AllowAnonymous]`
  deployment branding (name, logo, open-now) the app reads before login; `logo` is a path relative
  to the instance root, null when none is uploaded.
- `Areas/API/Controllers/DevicesController.cs` (`/API/Devices/register|unregister`) — stores the
  app's FCM device token for push (see **Mobile Push Notifications** above); `register` is bearer,
  `unregister` is `[AllowAnonymous]`.
- `Areas/API/Controllers/AccountsController.cs` is still the empty scaffold (returns placeholder
  strings); it is not wired to anything. Ignore it — real auth is `AuthController`.
- `Jwt` config lives in `appsettings.json` (`Key` ≥ 32 chars, set per instance like the connection
  string); Program.cs throws at startup if it's missing/short. CORS policy `MobileApi` is for the
  Flutter *web* build; native apps ignore CORS.

## Configuration & Secrets

### Database Provider Selection
`Program.cs` reads `DatabaseProvider` (`"PostgreSQL"` or `"SqlServer"`, default `SqlServer`) and configures the matching `DbContext`, Hangfire storage, and migration history schema (`public` vs `dbo`).

### Connection Strings (provider-dependent)
- **SqlServer**: the `DefaultConnection` value is AES-encrypted, decrypted in `Program.cs` via `AesEncryptionHelper.Decrypt()` with keys from env vars `AES_KEY` / `AES_IV` (defaults `"1234567890123456"`). Use the `Resources/deployment/EncryptConnString/` console app to produce an encrypted string.
- **PostgreSQL**: the `DefaultConnection` value is used as-is (plain text, no decryption).
- `appsettings.json` contains only `DefaultConnection` (the per-host profiles listed in `README.md` are gone); to switch hosts, replace its value. `EncryptConnString` supports `dotnet run -- enc|dec|test "<value>"`.

### Key appsettings.json Settings
- `DatabaseProvider` — `"PostgreSQL"` or `"SqlServer"`
- `Hangfire.IsEnabled` — set to `true` to enable background jobs; dashboard at `/hangfire`
- `PhoneSMSSetup` — GreenWeb SMS API token and endpoint
- `Serilog.MinimumLevel` — default `"Error"`

### Data Protection Keys
Persisted to `SMS_App/Keys/` for shared hosting stability. App name: `"SMS_App"`.

### User Secrets ID
`aspnet-SchoolManagementSystem-75AC8697-780A-4215-A7FE-E83F96B3C344`

## Adding a Complete CRUD Feature

1. Define entity in `SMS.Entities/` with data annotations
2. Add `DbSet<T>` to `SMS.DB/ApplicationDbContext.cs`
3. Add an idempotent schema script per provider under `Resources/sql/` (see Build & Run above, not a migration)
4. Create `I[Entity]Repository` in `SMS.DAL/Contracts/` and implement in `SMS.DAL/Repositories/`
5. Create `I[Entity]Manager` in `SMS.BLL/Contracts/` and implement in `SMS.BLL/Managers/`
6. Create ViewModels in `SMS_App/ViewModels/[Feature]/`
7. Create Controller at `SMS_App/Controllers/[Entity]Controller.cs` — inject manager only
8. Create Views at `SMS_App/Views/[Entity]/`
9. Register manager + repository in `SMS_App/Configurations/DependencyInjectionConfiguration.cs`
10. Add authorization policy in `AuthorizationPolicies.cs`, apply `[Authorize(Policy = "...")]` to actions, and add a menu `<item>` in `SMS_App/SiteMap.Config`

## Code Conventions

- All I/O operations use `async/await`; method names suffixed with `Async`
- `[ValidateAntiForgeryToken]` on all POST/PUT/DELETE actions
- `QueryTrackingBehavior.NoTracking` is set globally where the `DbContext` is registered in `Program.cs`; use `.AsTracking()` only when updating
- EF `EnableRetryOnFailure` is on for both providers, so a bare `Database.BeginTransaction()` throws at runtime. Wrap explicit transactions in `CreateExecutionStrategy().ExecuteAsync(...)`, as `AdmissionRepository.ExecuteInTransactionAsync` does.
- Avoid N+1 queries: pre-load all related data in the controller via `Dictionary<K,V>` caches or `.Include()`, never query the DB inside a view loop
- ViewModel naming: `[Entity][Operation]VM` (e.g., `StudentCreateVM`, `StudentListVM`)
- **Cross-platform (Linux deploy)**: format dates for `<input type="date">` with explicit `yyyy-MM-dd` (a culture-default `ToString()` breaks on Linux). PostgreSQL timestamp handling relies on `Npgsql.EnableLegacyTimestampBehavior` (set in `Program.cs`); be mindful of `DateTime` `Kind` when writing new date/time code.

## Deployment & Versioning

- Pushing to **`FinalDeployment`** (the deploy branch; `master` is the main integration branch) runs `.github/workflows/deploy.yml`, which releases that commit to **every** instance: Unityschoolbd (Windows/IIS shared hosting) and SchoolBD (the multi-tenant platform on the Linux VPS: every `*.schoolbd.net` school plus schoolbd.hekzor.com). Treat a push there as a production release; the workflow's manual "Run workflow" targets a single instance. DMCPS (eims.mcpsbd.com) and Curiosity (curiosity.mcpsbd.com) were retired on 2026-12-22 (moved to the platform) and are no longer deployed. Never deploy a feature branch to a server, and never hand-copy individual DLLs (a partial copy caused HTTP 500.31 on IIS).
- Windows instances get one **self-contained win-x64** package over FTP; CI keeps each server's `web.config` and only points `processPath` at `.\SMS_App.exe`. For SchoolBD, CI runs `Resources/deployment/eims-deploy.sh` over SSH on the build VPS (framework-dependent build; it only swaps and restarts a single-school app there if `eims-noble` is still enabled), then installs that build on the platform server.
- Every deploy is verified against the anonymous `/build-info` endpoint (`<version> <commit>`, mapped in `Program.cs`); the job fails if the instance isn't running the released commit.
- Deploys never touch `appsettings*.json`, `Keys/`, `logs/`, `App_Data/`, `wwwroot/Uploads/` or `wwwroot/Images/` — per-client config is edited on each server. Schema scripts in `Resources/sql/` must be run on every instance before pushing a release that needs them. Setup, secrets and adding a client: `Resources/deployment/CICD.md`.
- The product version is `VersionPrefix` in `Directory.Build.props` (bumped by hand); CI appends build number, commit, and timestamp, and `SMS_App/BuildInfo.cs` reads them back for the UI footer. Local builds show build `0` / commit `local`.
- **Every shipped change bumps the version** (SemVer: MAJOR = breaking/needs a schema script or user notice, MINOR = new feature, PATCH = fixes/UI/perf/CI only) and adds an entry to `CHANGELOG.md` (shown to users in the Version dialog via `SMS_App/ReleaseNotes.cs`, so write it in plain language per task; prefix pipeline-only entries with `CI` to hide them). `ReleaseNotes.cs` parses the file, so keep headings as `## [x.y.z] - yyyy-mm-dd`, groups as `### Added` / `### Fixed` / `### Changed`, and one `- ` bullet per task with continuation lines indented two spaces. Bump once per release, not once per commit: if `[Unreleased]`/the current version hasn't been deployed yet, add to it and raise the bump level only if the new change is bigger.
- `Resources/deployment/unityschoolbd/` holds the manual Windows fallback (`publish-windows.sh`, `DEPLOY.md`) and the `web.config` template CI uses when a server has none. For a manual Linux deploy run `eims-deploy.sh` on the box; the app runs as `www-data`, and `rsync -a` from a Mac rewrites ownership, so use `--no-owner --no-group` there.

## Notable Files

| File | Purpose |
|------|---------|
| `SMS_App/Program.cs` | Application entry point: DB provider, Identity, auth/session, Hangfire, middleware |
| `SMS_App/Configurations/DependencyInjectionConfiguration.cs` | `Addservices()` — every manager/repository registration |
| `SMS_App/SiteMap.Config` | Menu tree; each item binds a controller/action to a policy |
| `SMS.DB/ApplicationDbContext.cs` | EF Core context, inherits `IdentityDbContext` |
| `SMS_App/Configurations/AuthorizationPolicies.cs` | All claim-based authorization policies |
| `SMS_App/appsettings.json` | App configuration (encrypted connection strings) |
| `SMS_App/GlobalUI.cs` | Global UI constants |
| `SMS.DB/DesignTimeDbContextFactory.cs` | Provider-aware factory used by `dotnet ef` at design time |
| `SMS_App/Utilities/Reports/*.cs` | QuestPDF report builders (admit card, mark sheet, attendance, payments, etc.) |
| `SMS_App/Controllers/ReportsController.cs` | Entry point that invokes the QuestPDF builders |
| `Resources/docker/setup-eims-postgres.ps1` | Spins up a local PostgreSQL 16 container and restores the DB dump |
| `Resources/deployment/` | Linux deploy assets: `deploy.sh`, `eims-instance.service` (systemd), `nginx-school.conf`, `EncryptConnString/` (connection-string encryptor) |
| `README.md` | Partly stale: it says migrations run from `SMS_App/` and that reports are RDLC; trust this file instead |
| `Resources/sql*`, `Resources/StudentMigrationScripts/` | Raw SQL — stored procs, views, functions, data-migration scripts run outside EF |
| `SMS_App/MultiTenancy/`, `SMS.BLL/MultiTenancy/` | Tenant resolution, per-school DbContext/files, tenant claims, `platform` CLI |
| `docs/` | Multi-tenant audit, architecture, migration, security, roadmap |
| `SchoolManagementSystem.sln` | Solution file (the only one) |

## Reference Documentation

- `README.md` — Feature overview and setup instructions  
- `CODING_STANDARDS.md` (root and per-layer) — Naming conventions, SOLID patterns  
- `PERFORMANCE_FIXES.md` — N+1 query optimization example for StudentFeeAllocations  
- `Resources/deployment/CICD.md` — Per-instance GitHub Environments, secrets, and what the pipeline never overwrites
