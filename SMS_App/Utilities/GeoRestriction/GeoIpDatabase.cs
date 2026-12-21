using MaxMind.Db;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>
    /// Finds the country of an IP address with the free DB-IP "IP to Country Lite" database
    /// (CC BY 4.0, https://db-ip.com, refreshed monthly). The file is not in git: each server downloads
    /// it into App_Data/GeoData (deploys never touch App_Data) and keeps it current through
    /// <see cref="GeoDatabaseUpdater"/>. It is read fully into memory (about 8 MB), so replacing the
    /// file never disturbs lookups in progress. Shared by every school of a deployment.
    /// </summary>
    public class GeoIpDatabase
    {
        public const string FileName = "dbip-country-lite.mmdb";
        public const string Attribution = "IP Geolocation by DB-IP";
        public const string AttributionUrl = "https://db-ip.com";
        private const string DownloadUrl = "https://download.db-ip.com/free/dbip-country-lite-{0}.mmdb.gz";

        private readonly string _folder;
        private readonly IHttpClientFactory _http;
        private readonly ILogger<GeoIpDatabase> _logger;
        private readonly SemaphoreSlim _updating = new(1, 1);
        private volatile Reader _reader;

        public GeoIpDatabase(IWebHostEnvironment env, IHttpClientFactory http, ILogger<GeoIpDatabase> logger)
        {
            _folder = Path.Combine(env.ContentRootPath, "App_Data", "GeoData");
            _http = http;
            _logger = logger;
        }

        public string FilePath => Path.Combine(_folder, FileName);

        /// <summary>True once a database is loaded; until then the country check lets everyone in.</summary>
        public bool IsLoaded => _reader != null;

        /// <summary>When DB-IP built the loaded data (UTC), or null.</summary>
        public DateTime? BuildDate => _reader?.Metadata.BuildDate;

        /// <summary>Last download or load problem, shown on the Country Access page.</summary>
        public string LastError { get; private set; }
        public DateTime? LastChecked { get; private set; }

        /// <summary>ISO country code of the address, or null when it is not in the database (or none is loaded).</summary>
        public string Lookup(IPAddress address)
        {
            var reader = _reader;
            if (reader == null || address == null) return null;
            try
            {
                return Lookup(reader, address)?.ToUpperInvariant();
            }
            catch (Exception ex) when (ex is InvalidDatabaseException or ArgumentException)
            {
                _logger.LogWarning(ex, "Country lookup failed for {Address}.", address);
                return null;
            }
        }

        /// <summary>Loads the saved file when there is one. Returns false when none is saved or it is damaged.</summary>
        public bool TryLoadSaved()
        {
            if (!File.Exists(FilePath)) return false;
            try
            {
                _reader = Open(FilePath);
                LastError = null;
                return true;
            }
            catch (Exception ex)
            {
                LastError = "The saved country database could not be read: " + ex.Message;
                _logger.LogWarning(ex, "Could not load {File}.", FilePath);
                return false;
            }
        }

        /// <summary>
        /// Downloads this month's database (or last month's, early in a month), checks it, then swaps it
        /// in. Skipped when the loaded one is less than <paramref name="maxAgeDays"/> old, unless forced.
        /// </summary>
        public async Task<bool> UpdateAsync(bool force, int maxAgeDays, CancellationToken cancel)
        {
            if (!force && BuildDate.HasValue && DateTime.UtcNow - BuildDate.Value < TimeSpan.FromDays(maxAgeDays)) return true;
            if (!await _updating.WaitAsync(0, cancel)) return IsLoaded; // another update is running
            try
            {
                LastChecked = DateTime.UtcNow;
                Directory.CreateDirectory(_folder);
                var client = _http.CreateClient(nameof(GeoIpDatabase));
                client.Timeout = TimeSpan.FromMinutes(3);
                var month = DateTime.UtcNow;
                for (var attempt = 0; attempt < 2; attempt++, month = month.AddMonths(-1))
                {
                    var url = string.Format(CultureInfo.InvariantCulture, DownloadUrl, month.ToString("yyyy-MM", CultureInfo.InvariantCulture));
                    using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel);
                    if (response.StatusCode == HttpStatusCode.NotFound) continue;
                    response.EnsureSuccessStatusCode();

                    var temp = FilePath + ".download";
                    await using (var body = await response.Content.ReadAsStreamAsync(cancel))
                    await using (var gzip = new GZipStream(body, CompressionMode.Decompress))
                    await using (var file = File.Create(temp))
                        await gzip.CopyToAsync(file, cancel);

                    var fresh = Open(temp); // throws when the download is not a valid database
                    if (!string.Equals(Lookup(fresh, IPAddress.Parse("8.8.8.8")), "US", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("The downloaded file does not look like a country database.");
                    File.Move(temp, FilePath, overwrite: true);
                    _reader = fresh;
                    LastError = null;
                    _logger.LogInformation("Country database updated ({Url}, built {Built:yyyy-MM-dd}).", url, fresh.Metadata.BuildDate);
                    return true;
                }
                LastError = "No country database was published for this or last month.";
                return IsLoaded;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LastError = "Downloading the country database failed: " + ex.Message;
                _logger.LogWarning(ex, "Country database update failed.");
                return IsLoaded;
            }
            finally
            {
                _updating.Release();
            }
        }

        private static Reader Open(string path) => new(path, FileAccessMode.Memory);

        private static string Lookup(Reader reader, IPAddress address)
        {
            var record = reader.Find<Dictionary<string, object>>(address);
            return record != null && record.TryGetValue("country", out var country)
                && country is IDictionary<string, object> c && c.TryGetValue("iso_code", out var iso)
                ? iso?.ToString()
                : null;
        }
    }
}
