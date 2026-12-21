using SMS.BLL.Contracts;
using SMS.DAL.Contracts;
using SMS.Entities.Security;
using System;
using System.Threading.Tasks;

namespace SMS.BLL.Managers.GeoRestriction
{
    public class GeoRestrictionManager : IGeoRestrictionManager
    {
        private readonly IGeoRestrictionRepository _repo;

        public GeoRestrictionManager(IGeoRestrictionRepository repo)
        {
            _repo = repo;
        }

        public async Task<GeoRestrictionSetting> GetSettingAsync() =>
            await _repo.GetSettingAsync() ?? new GeoRestrictionSetting { AbroadCountries = GeoCountries.SuggestedAbroad };

        public GeoRestrictionResult Validate(GeoRestrictionSetting input)
        {
            if (input == null) return GeoRestrictionResult.Fail("The settings are empty.");

            var home = GeoRestrictionRules.ParseCountries(input.HomeCountries, out var badHome);
            if (badHome.Count > 0) return GeoRestrictionResult.Fail("Unknown country code: {0}", string.Join(", ", badHome));
            var abroad = GeoRestrictionRules.ParseCountries(input.AbroadCountries, out var badAbroad);
            if (badAbroad.Count > 0) return GeoRestrictionResult.Fail("Unknown country code: {0}", string.Join(", ", badAbroad));
            if (input.IsEnabled && home.Count == 0) return GeoRestrictionResult.Fail("Choose at least one full-access country.");
            abroad.RemoveAll(home.Contains);

            GeoRestrictionRules.ParseRanges(input.AllowedIps, out var badIps);
            if (badIps.Count > 0) return GeoRestrictionResult.Fail("Not a valid IP address or range: {0}", string.Join(", ", badIps));
            if (!Enum.IsDefined(input.OtherCountriesMode)) return GeoRestrictionResult.Fail("Choose what happens to other countries.");
            if (input.AbroadSignInLimit < 1 || input.AbroadSignInLimit > 50)
                return GeoRestrictionResult.Fail("Sign-in attempts from abroad must be between 1 and 50.");

            input.HomeCountries = GeoRestrictionRules.JoinCountries(home);
            input.AbroadCountries = GeoRestrictionRules.JoinCountries(abroad);
            input.AllowedIps = string.IsNullOrWhiteSpace(input.AllowedIps) ? null : input.AllowedIps.Trim();
            if ((input.HomeCountries?.Length ?? 0) > 1000 || (input.AbroadCountries?.Length ?? 0) > 1000 || (input.AllowedIps?.Length ?? 0) > 2000)
                return GeoRestrictionResult.Fail("The lists are too long.");
            return GeoRestrictionResult.Success();
        }

        public async Task<GeoRestrictionResult> SaveAsync(GeoRestrictionSetting input, string user)
        {
            var check = Validate(input);
            if (!check.Ok) return check;

            var now = DateTime.Now;
            var setting = await _repo.GetSettingForUpdateAsync();
            if (setting == null)
            {
                setting = new GeoRestrictionSetting { CreatedBy = user, CreatedAt = now };
                _repo.AddSetting(setting);
            }
            setting.IsEnabled = input.IsEnabled;
            setting.HomeCountries = input.HomeCountries;
            setting.AbroadCountries = input.AbroadCountries;
            setting.OtherCountriesMode = input.OtherCountriesMode;
            setting.AbroadSignInLimit = input.AbroadSignInLimit;
            setting.AllowUnknown = input.AllowUnknown;
            setting.AllowedIps = input.AllowedIps;
            setting.EditedBy = user;
            setting.EditedAt = now;
            await _repo.SaveChangesAsync();
            return GeoRestrictionResult.Success();
        }
    }
}
