using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.BLL.MultiTenancy;
using SMS.Entities.Security;
using System;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Accounts
{
    /// <summary>
    /// The school's two-step sign-in setting, cached for a minute per school (it is read on every
    /// sign-in and every page). Saving the setting clears it at once.
    /// </summary>
    public class TwoFactorSettingsCache
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);
        private readonly IMemoryCache _cache;
        private readonly ITenantContext _tenant;
        private readonly ITwoFactorSettingManager _manager;
        private readonly ILogger<TwoFactorSettingsCache> _logger;

        public TwoFactorSettingsCache(IMemoryCache cache, ITenantContext tenant, ITwoFactorSettingManager manager,
            ILogger<TwoFactorSettingsCache> logger)
        {
            _cache = cache;
            _tenant = tenant;
            _manager = manager;
            _logger = logger;
        }

        private string Key => _tenant.Scoped("two-factor-settings");

        /// <summary>The setting, or a switched-off one when it cannot be read (a school without the table yet).</summary>
        public async Task<TwoFactorSetting> GetAsync()
        {
            if (_cache.TryGetValue(Key, out TwoFactorSetting cached)) return cached;
            TwoFactorSetting setting;
            try
            {
                setting = await _manager.GetSettingAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reading the two-step sign-in setting failed; it is treated as off.");
                setting = new TwoFactorSetting { Mode = TwoFactorMode.Off };
            }
            _cache.Set(Key, setting, Lifetime);
            return setting;
        }

        public void Invalidate() => _cache.Remove(Key);
    }
}
