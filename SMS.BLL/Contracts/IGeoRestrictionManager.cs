using SMS.Entities.Security;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    /// <summary>Reads and saves the school's country access settings (Admin › Security Setup › Country Access).</summary>
    public interface IGeoRestrictionManager
    {
        /// <summary>The saved settings, or a new switched-off one when none is saved yet.</summary>
        Task<GeoRestrictionSetting> GetSettingAsync();

        /// <summary>Checks and cleans the input (country codes, IP list, limits) without saving it.</summary>
        GeoRestrictionResult Validate(GeoRestrictionSetting input);

        Task<GeoRestrictionResult> SaveAsync(GeoRestrictionSetting input, string user);
    }
}
