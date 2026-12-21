using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.BLL.MultiTenancy;
using SMS.Entities.Security;
using System;
using System.Threading.Tasks;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>
    /// The school's country settings, cached for a minute per school so the check costs no database
    /// call on most requests. Saving the settings clears the cache at once.
    /// </summary>
    public class GeoRestrictionSettingsCache
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);
        private readonly IMemoryCache _cache;
        private readonly ITenantContext _tenant;
        private readonly IGeoRestrictionManager _manager;
        private readonly ILogger<GeoRestrictionSettingsCache> _logger;

        public GeoRestrictionSettingsCache(IMemoryCache cache, ITenantContext tenant, IGeoRestrictionManager manager,
            ILogger<GeoRestrictionSettingsCache> logger)
        {
            _cache = cache;
            _tenant = tenant;
            _manager = manager;
            _logger = logger;
        }

        private string Key => _tenant.Scoped("geo-restriction-settings");

        /// <summary>The settings, or a switched-off one when they cannot be read (a school without the table yet is never locked out).</summary>
        public async Task<GeoRestrictionSetting> GetAsync()
        {
            if (_cache.TryGetValue(Key, out GeoRestrictionSetting cached)) return cached;
            GeoRestrictionSetting setting;
            try
            {
                setting = await _manager.GetSettingAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reading the country access settings failed; the check is skipped.");
                setting = new GeoRestrictionSetting { IsEnabled = false };
            }
            _cache.Set(Key, setting, Lifetime);
            return setting;
        }

        public void Invalidate() => _cache.Remove(Key);
    }
}
