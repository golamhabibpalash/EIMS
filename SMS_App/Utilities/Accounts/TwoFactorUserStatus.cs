using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using SMS.BLL.MultiTenancy;
using SMS.Entities;
using System;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Accounts
{
    /// <summary>
    /// Whether a user has set up an authenticator app, cached for a few minutes per school and user so the
    /// "required for your role" check costs no database call on most pages. Every change clears it.
    /// </summary>
    public class TwoFactorUserStatus
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
        private readonly IMemoryCache _cache;
        private readonly ITenantContext _tenant;
        private readonly UserManager<ApplicationUser> _users;

        public TwoFactorUserStatus(IMemoryCache cache, ITenantContext tenant, UserManager<ApplicationUser> users)
        {
            _cache = cache;
            _tenant = tenant;
            _users = users;
        }

        private string Key(string userId) => _tenant.Scoped("two-factor-user:" + userId);

        public async Task<bool> IsEnabledAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return false;
            if (_cache.TryGetValue(Key(userId), out bool enabled)) return enabled;
            var user = await _users.FindByIdAsync(userId);
            enabled = user != null && user.TwoFactorEnabled;
            _cache.Set(Key(userId), enabled, Lifetime);
            return enabled;
        }

        public void Invalidate(string userId)
        {
            if (!string.IsNullOrEmpty(userId)) _cache.Remove(Key(userId));
        }
    }
}
