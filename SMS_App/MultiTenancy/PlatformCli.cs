using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SMS.BLL.MultiTenancy;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.Platform;
using SMS_App.Configurations;

namespace SMS_App.MultiTenancy
{
    /// <summary>
    /// Server-side administration of the tenant registry: `SMS_App platform &lt;command&gt; [--option value]`.
    /// Runs with the app's own configuration (appsettings + env vars), needs MultiTenancy:Enabled=true,
    /// and exits without starting the web server. Passwords are read from environment variables
    /// (--password-env NAME) so they never appear in shell history or process listings.
    /// </summary>
    public static class PlatformCli
    {
        public static bool IsInvocation(string[] args) =>
            args.Length > 0 && string.Equals(args[0], "platform", StringComparison.OrdinalIgnoreCase);

        private const string Usage = @"SchoolBD platform commands (multi-tenant mode):
  platform init                                   create the SchoolBD_PlatformDB tables (idempotent)
  platform server-add   --name N --provider SqlServer|PostgreSQL --host H [--port P] [--options ""k=v;...""]
  platform tenant-add   --code abc --name ""ABC School"" [--display ""ABC""]
  platform tenant-db    --code abc --server N --database abcDB --user U --password-env VAR
  platform tenant-init  --code abc --admin-email E --admin-password-env VAR   (create schema if empty + seed admin, menu and admin permissions; safe to re-run)
  platform domain-add   --code abc --domain abc.schoolbd.net [--primary]
  platform domain-verify --domain abcschool.edu.bd
  platform tenant-status --code abc --status Active|Suspended|Disabled
  platform tenant-check --code abc                (test the school database connection)
  platform tenant-backfill-logins --code abc [--apply]   (create missing student logins + repair the Student role; previews unless --apply)
  platform apply-schema [--code abc]              (apply new feature tables/permissions to one school, or ALL schools when --code is omitted; idempotent)
  platform list";

        public static async Task<int> RunAsync(IServiceProvider services, string[] args)
        {
            var mode = services.GetRequiredService<TenancyMode>();
            if (!mode.IsMultiTenant)
            {
                Console.Error.WriteLine("Set MultiTenancy:Enabled=true (and the platform connection) before using platform commands.");
                return 2;
            }

            var command = args.Length > 1 ? args[1].ToLowerInvariant() : "help";
            var opts = ParseOptions(args.Skip(2).ToArray());

            using var scope = services.CreateScope();
            var admin = scope.ServiceProvider.GetRequiredService<ITenantAdministrationManager>();

            try
            {
                AdminResult result;
                switch (command)
                {
                    case "init":
                        var created = await admin.InitializePlatformAsync();
                        Console.WriteLine(created ? "Platform database tables created." : "Platform database already exists; nothing changed.");
                        return 0;

                    case "server-add":
                        result = await admin.AddDatabaseServerAsync(Req(opts, "name"),
                            Enum.Parse<DatabaseProviderKind>(Req(opts, "provider"), ignoreCase: true),
                            Req(opts, "host"), opts.TryGetValue("port", out var port) ? int.Parse(port) : null, Opt(opts, "options"));
                        break;

                    case "tenant-add":
                        result = await admin.AddTenantAsync(Req(opts, "code"), Req(opts, "name"), Opt(opts, "display"));
                        break;

                    case "tenant-db":
                        result = await admin.SetTenantDatabaseAsync(Req(opts, "code"), Req(opts, "server"), Req(opts, "database"),
                            new DatabaseCredentials(Req(opts, "user"), Secret(opts, "password-env")));
                        break;

                    case "tenant-init":
                        result = await InitTenantDatabaseAsync(services, Req(opts, "code"), Req(opts, "admin-email"), Secret(opts, "admin-password-env"));
                        break;

                    case "domain-add":
                        result = await admin.AddDomainAsync(Req(opts, "code"), Req(opts, "domain"), opts.ContainsKey("primary"));
                        break;

                    case "domain-verify":
                        result = await admin.VerifyDomainAsync(Req(opts, "domain"));
                        break;

                    case "tenant-status":
                        result = await admin.SetTenantStatusAsync(Req(opts, "code"), Enum.Parse<TenantStatus>(Req(opts, "status"), ignoreCase: true));
                        break;

                    case "tenant-check":
                        result = await admin.TestTenantDatabaseAsync(Req(opts, "code"));
                        break;

                    case "tenant-backfill-logins":
                        result = await BackfillStudentLoginsAsync(services, Req(opts, "code"), opts.ContainsKey("apply"));
                        break;

                    case "apply-schema":
                        result = await ApplySchemaAsync(services, Opt(opts, "code"));
                        break;

                    case "list":
                        foreach (var t in await admin.ListTenantsAsync())
                        {
                            var db = t.DatabaseConnections.FirstOrDefault(c => c.IsPrimary);
                            Console.WriteLine($"{t.Id,4}  {t.TenantCode,-16} {t.Status,-12} db={(db == null ? "-" : $"{db.DatabaseServer?.ServerName}/{db.DatabaseName} ({db.Status})")}");
                            foreach (var d in t.Domains)
                            {
                                Console.WriteLine($"        {d.Domain} [{d.DomainType}{(d.IsPrimary ? ", primary" : "")}{(d.IsActive ? ", active" : ", INACTIVE")}{(d.IsVerified ? "" : ", unverified")}]");
                            }
                        }
                        return 0;

                    default:
                        Console.WriteLine(Usage);
                        return command == "help" ? 0 : 2;
                }

                (result.Ok ? Console.Out : Console.Error).WriteLine(result.Message);
                return result.Ok ? 0 : 1;
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine(ex.Message);
                Console.Error.WriteLine(Usage);
                return 2;
            }
        }

        /// <summary>
        /// Creates the school schema from the current EF model if the database is empty
        /// (EnsureCreated is a no-op on a database that already has tables, so existing school
        /// databases are never altered), then seeds roles and the school's own admin account.
        /// </summary>
        private static async Task<AdminResult> InitTenantDatabaseAsync(IServiceProvider services, string code, string adminEmail, string adminPassword)
        {
            using var lookupScope = services.CreateScope();
            var catalog = lookupScope.ServiceProvider.GetRequiredService<ITenantCatalog>();
            var resolution = await catalog.ResolveCodeAsync(code, requireActive: false);
            if (resolution.Tenant?.ConnectionString == null)
            {
                return AdminResult.Error($"Cannot initialise '{code}': {resolution.Reason}");
            }

            using var scope = services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Set(resolution.Tenant);
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var created = await db.Database.EnsureCreatedAsync();

            // EnsureCreated only builds a brand-new DB, so an existing school never gets tables added
            // for a new feature. Apply the curated idempotent scripts (same ones the single-tenant
            // startup runs) so re-running tenant-init brings an existing school fully up to date.
            await SMS_App.Configurations.SchemaBootstrapper.ApplyAsync(db);

            var seed = await DbSeeder.SeedAsync(db, scope.ServiceProvider, adminEmail, adminPassword);
            if (!seed.Succeeded)
            {
                return AdminResult.Error("Schema ready, but the admin account was not created: " + string.Join("; ", seed.Errors.Select(e => e.Description)));
            }

            // Without modules + claims the school's menu is empty and every page is denied.
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                return AdminResult.Error($"Schema ready, but admin {adminEmail} was not found after seeding.");
            }
            var permissions = await PermissionSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<ViewModels.ModuleSubModuleVM.SiteMap>(), userManager, admin);

            return AdminResult.Success($"{resolution.Tenant}: schema {(created ? "created" : "already present")}, admin {adminEmail} ready; permissions {permissions}.");
        }

        /// <summary>
        /// Applies the curated idempotent schema scripts (see <see cref="SMS_App.Configurations.SchemaBootstrapper"/>)
        /// to one school (<paramref name="code"/>) or every school when it is null — the multi-tenant
        /// counterpart of the single-tenant startup bootstrap. Brings existing school databases up to
        /// date with a release's new tables/permissions without touching their data. Idempotent; one
        /// school failing does not stop the rest.
        /// </summary>
        private static async Task<AdminResult> ApplySchemaAsync(IServiceProvider services, string code)
        {
            using var lookupScope = services.CreateScope();
            var admin = lookupScope.ServiceProvider.GetRequiredService<ITenantAdministrationManager>();
            var catalog = lookupScope.ServiceProvider.GetRequiredService<ITenantCatalog>();

            var codes = string.IsNullOrWhiteSpace(code)
                ? (await admin.ListTenantsAsync()).Select(t => t.TenantCode).ToList()
                : new System.Collections.Generic.List<string> { code };
            if (codes.Count == 0) return AdminResult.Error("No schools found in the registry.");

            int ok = 0, failed = 0;
            foreach (var c in codes)
            {
                var resolution = await catalog.ResolveCodeAsync(c, requireActive: false);
                if (resolution.Tenant?.ConnectionString == null)
                {
                    Console.Error.WriteLine($"  {c}: skipped ({resolution.Reason})");
                    failed++;
                    continue;
                }
                try
                {
                    using var scope = services.CreateScope();
                    scope.ServiceProvider.GetRequiredService<ITenantContext>().Set(resolution.Tenant);
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    await SMS_App.Configurations.SchemaBootstrapper.ApplyAsync(db);
                    Console.WriteLine($"  {c}: schema applied");
                    ok++;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"  {c}: FAILED - {ex.Message}");
                    failed++;
                }
            }

            return failed == 0
                ? AdminResult.Success($"apply-schema complete: {ok} school(s) updated.")
                : AdminResult.Error($"apply-schema finished: {ok} ok, {failed} failed (see messages above).");
        }

        /// <summary>
        /// Creates a login for every student that has none and makes sure every student
        /// login carries the "Student" role. Needed to repair schools whose bulk import
        /// ran before the Student role existed: those imports saved the students but could
        /// not create (most of) their logins. Previews the counts unless --apply is passed;
        /// with --apply it prints a CSV of the new credentials to stdout so they can be
        /// distributed. Idempotent: re-running only touches students still missing a login.
        /// </summary>
        private static async Task<AdminResult> BackfillStudentLoginsAsync(IServiceProvider services, string code, bool apply)
        {
            using var lookupScope = services.CreateScope();
            var catalog = lookupScope.ServiceProvider.GetRequiredService<ITenantCatalog>();
            var resolution = await catalog.ResolveCodeAsync(code, requireActive: false);
            if (resolution.Tenant?.ConnectionString == null)
            {
                return AdminResult.Error($"Cannot backfill '{code}': {resolution.Reason}");
            }

            using var scope = services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Set(resolution.Tenant);
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            if (!await roleManager.RoleExistsAsync("Student"))
                await roleManager.CreateAsync(new IdentityRole("Student"));

            var students = await db.Student
                .Select(s => new { s.Name, s.UniqueId, s.ClassRoll, s.PhoneNo, s.Email })
                .ToListAsync();

            // Student logins are linked by UserType 's' + ReferenceId == numeric UniqueId.
            var existingByRef = (await userManager.Users
                    .Where(u => u.UserType == 's')
                    .Select(u => new { u.Id, u.ReferenceId })
                    .ToListAsync())
                .GroupBy(u => u.ReferenceId)
                .ToDictionary(g => g.Key, g => g.First().Id);

            int created = 0, roleFixed = 0, skipped = 0, failed = 0;
            var csv = new StringBuilder();
            csv.AppendLine("Name,ClassRoll,UserName,Password,PhoneNo");

            foreach (var student in students)
            {
                if (!int.TryParse(student.UniqueId, out int referenceId))
                {
                    skipped++;
                    continue;
                }

                if (existingByRef.TryGetValue(referenceId, out var existingUserId))
                {
                    // Login exists; only make sure it is in the Student role (the aborted
                    // imports created a handful of logins but never assigned the role).
                    var existing = await userManager.FindByIdAsync(existingUserId);
                    if (existing != null && !await userManager.IsInRoleAsync(existing, "Student"))
                    {
                        if (apply) await userManager.AddToRoleAsync(existing, "Student");
                        roleFixed++;
                    }
                    continue;
                }

                if (!apply)
                {
                    created++;
                    continue;
                }

                var user = new ApplicationUser
                {
                    UserName = student.UniqueId,
                    Email = student.Email,
                    EmailConfirmed = true,
                    PhoneNumberConfirmed = true,
                    PhoneNumber = student.PhoneNo,
                    NormalizedUserName = student.Name,
                    UserType = 's',
                    ReferenceId = referenceId
                };

                string password = GenerateLoginPassword();
                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    failed++;
                    Console.Error.WriteLine($"  [skip] {student.UniqueId} ({student.Name}): {string.Join("; ", result.Errors.Select(e => e.Description))}");
                    continue;
                }

                await userManager.AddToRoleAsync(user, "Student");
                created++;
                csv.AppendLine($"{CsvCell(student.Name)},{student.ClassRoll},{CsvCell(student.UniqueId)},{CsvCell(password)},{CsvCell(student.PhoneNo)}");
            }

            if (!apply)
            {
                return AdminResult.Success(
                    $"{resolution.Tenant}: {students.Count} students; {created} login(s) WOULD be created, " +
                    $"{roleFixed} existing login(s) WOULD get the Student role, {skipped} skipped (non-numeric id). " +
                    "Re-run with --apply to make the changes.");
            }

            Console.WriteLine();
            Console.WriteLine("----- BEGIN NEW STUDENT CREDENTIALS (CSV) -----");
            Console.Write(csv.ToString());
            Console.WriteLine("----- END NEW STUDENT CREDENTIALS (CSV) -----");
            Console.WriteLine();

            return AdminResult.Success(
                $"{resolution.Tenant}: {created} login(s) created, {roleFixed} role(s) repaired, " +
                $"{skipped} skipped (non-numeric id), {failed} failed. Save the CSV above - the passwords are not stored.");
        }

        private static string GenerateLoginPassword()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var random = new Random();
            return new string(Enumerable.Repeat(chars, 6).Select(s => s[random.Next(s.Length)]).ToArray());
        }

        private static string CsvCell(string value)
        {
            value ??= string.Empty;
            return value.Contains(',') || value.Contains('"') || value.Contains('\n')
                ? "\"" + value.Replace("\"", "\"\"") + "\""
                : value;
        }

        private static Dictionary<string, string> ParseOptions(string[] args)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("--", StringComparison.Ordinal))
                {
                    throw new ArgumentException($"Unexpected argument '{args[i]}'.");
                }
                var key = args[i][2..];
                var hasValue = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
                result[key] = hasValue ? args[++i] : "true";
            }
            return result;
        }

        private static string Req(Dictionary<string, string> opts, string key) =>
            opts.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
                ? value
                : throw new ArgumentException($"--{key} is required.");

        private static string Opt(Dictionary<string, string> opts, string key) => opts.TryGetValue(key, out var value) ? value : null;

        private static string Secret(Dictionary<string, string> opts, string key)
        {
            var variable = Req(opts, key);
            var value = Environment.GetEnvironmentVariable(variable);
            return string.IsNullOrEmpty(value)
                ? throw new ArgumentException($"Environment variable {variable} (from --{key}) is empty.")
                : value;
        }
    }
}
