using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>
    /// Loads the saved country database at start-up and downloads a fresh one when it is missing or
    /// more than <see cref="MaxAgeDays"/> days old, checking once a day. Set
    /// <c>GeoRestriction:AutoUpdate=false</c> to stop the downloads (the Country Access page can still
    /// update it by hand).
    /// </summary>
    public class GeoDatabaseUpdater : BackgroundService
    {
        public const int MaxAgeDays = 35;
        private readonly GeoIpDatabase _database;
        private readonly IConfiguration _config;
        private readonly ILogger<GeoDatabaseUpdater> _logger;

        public GeoDatabaseUpdater(GeoIpDatabase database, IConfiguration config, ILogger<GeoDatabaseUpdater> logger)
        {
            _database = database;
            _config = config;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _database.TryLoadSaved();
            if (!_config.GetValue("GeoRestriction:AutoUpdate", true)) return;

            // Let the app finish starting before the first download.
            try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }
            catch (OperationCanceledException) { return; }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await _database.UpdateAsync(force: false, MaxAgeDays, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Country database check failed.");
                }
                try { await Task.Delay(TimeSpan.FromHours(24), stoppingToken); }
                catch (OperationCanceledException) { return; }
            }
        }
    }
}
