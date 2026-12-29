using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.DB;

namespace SMS_App.Configurations;

/// <summary>
/// Self-applies curated, idempotent schema/permission scripts on startup.
///
/// EF's <c>EnsureCreated</c> only builds a brand-new database, so tables added to an
/// already-existing instance never appear on their own — which is why new features used to need a
/// SQL script run by hand on every server. Each script listed here is idempotent
/// (<c>CREATE ... IF NOT EXISTS</c> / <c>WHERE NOT EXISTS</c>), so running them on every boot is
/// safe: a no-op where already applied, a create where not. That lets a new feature's tables reach
/// every instance's own database automatically on the next deploy, with no manual SQL and without
/// giving CI any database access.
///
/// Rules: add ONLY re-runnable schema/permission scripts here, never one-off data migrations.
/// Runs in single-tenant mode only (see Program.cs); multi-tenant schools are initialised by the
/// platform CLI. Failures are logged, never fatal — the next boot retries.
/// </summary>
public static class SchemaBootstrapper
{
    // Base names, applied in order; the provider suffix + ".sql" is appended. Tables must come
    // before the permission script that references their menu.
    private static readonly string[] Scripts = { "UserNotifications", "Evaluation", "Evaluation_Claims", "Institute_AppName", "Institute_NameBangla", "Accounting", "Accounting_Claims", "Inventory", "Inventory_Claims", "GeoRestriction", "GeoRestriction_Claims", "ReportSignatures", "ReportSignatures_Claims", "StudentClassHistory", "StudentPromotion_Claims", "Donations", "Donations_Claims", "TwoFactor", "TwoFactor_Claims" };

    public static async Task ApplyAsync(ApplicationDbContext db)
    {
        var provider = (db.Database.ProviderName ?? "").Contains("Npgsql") ? "PostgreSQL" : "SqlServer";

        foreach (var name in Scripts)
        {
            var resourceName = $"SMS_App.sql.{name}_{provider}.sql";
            var sql = ReadEmbedded(resourceName);
            if (string.IsNullOrWhiteSpace(sql))
            {
                Console.Error.WriteLine($"[SchemaBootstrapper] script not found: {resourceName}");
                continue;
            }

            try
            {
                var strategy = db.Database.CreateExecutionStrategy();
                await strategy.ExecuteAsync(() => db.Database.ExecuteSqlRawAsync(sql));
                Console.WriteLine($"[SchemaBootstrapper] applied {name}_{provider}.sql");
            }
            catch (Exception ex)
            {
                // Non-fatal: scripts are idempotent, so the next boot retries. Never take the whole
                // app down over one schema step.
                Console.Error.WriteLine($"[SchemaBootstrapper] {name}_{provider}.sql failed (non-fatal): {ex.Message}");
            }
        }
    }

    private static string ReadEmbedded(string resourceName)
    {
        var asm = typeof(SchemaBootstrapper).Assembly;
        using var stream = asm.GetManifestResourceStream(resourceName);
        if (stream == null) return null;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
