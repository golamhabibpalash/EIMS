using SMS.BLL.Contracts;
using SMS.DAL.Contracts;
using SMS.Entities.Security;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.BLL.Managers.TwoFactor
{
    public class TwoFactorSettingManager : ITwoFactorSettingManager
    {
        private readonly ITwoFactorSettingRepository _repo;

        public TwoFactorSettingManager(ITwoFactorSettingRepository repo)
        {
            _repo = repo;
        }

        public async Task<TwoFactorSetting> GetSettingAsync() =>
            await _repo.GetSettingAsync() ?? new TwoFactorSetting { Mode = TwoFactorMode.Off };

        public TwoFactorSettingResult Validate(TwoFactorSetting input, IEnumerable<string> knownRoles)
        {
            if (input == null) return TwoFactorSettingResult.Fail("The settings are empty.");
            if (!Enum.IsDefined(input.Mode)) return TwoFactorSettingResult.Fail("Choose whether two-step sign-in is off, optional or required.");

            var known = (knownRoles ?? Enumerable.Empty<string>()).ToList();
            // Keep only roles that exist, spelt as they are stored.
            var roles = TwoFactorRules.ParseRoles(input.RequiredRoles)
                .Select(r => known.FirstOrDefault(k => string.Equals(k, r, StringComparison.OrdinalIgnoreCase)))
                .Where(r => r != null);
            input.RequiredRoles = TwoFactorRules.JoinRoles(roles);

            if (input.Mode == TwoFactorMode.Required && input.RequiredRoles == null)
                return TwoFactorSettingResult.Fail("Choose at least one role that must use two-step sign-in.");
            if ((input.RequiredRoles?.Length ?? 0) > 1000) return TwoFactorSettingResult.Fail("Too many roles are chosen.");
            return TwoFactorSettingResult.Success();
        }

        public async Task<TwoFactorSettingResult> SaveAsync(TwoFactorSetting input, IEnumerable<string> knownRoles, string user)
        {
            var check = Validate(input, knownRoles);
            if (!check.Ok) return check;

            var now = DateTime.Now;
            var setting = await _repo.GetSettingForUpdateAsync();
            if (setting == null)
            {
                setting = new TwoFactorSetting { CreatedBy = user, CreatedAt = now };
                _repo.AddSetting(setting);
            }
            setting.Mode = input.Mode;
            // The chosen roles are kept when switching away from Required, so switching back restores them.
            setting.RequiredRoles = input.RequiredRoles;
            setting.AllowRememberDevice = input.AllowRememberDevice;
            setting.AllowPasswordReset = input.AllowPasswordReset;
            setting.EditedBy = user;
            setting.EditedAt = now;
            await _repo.SaveChangesAsync();
            return TwoFactorSettingResult.Success();
        }
    }
}
