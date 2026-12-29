using SMS.Entities.Security;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    public interface ITwoFactorSettingManager
    {
        /// <summary>The school's setting, or a switched-off one when none is saved.</summary>
        Task<TwoFactorSetting> GetSettingAsync();

        /// <summary>Checks and tidies the input; <paramref name="knownRoles"/> are the roles that exist.</summary>
        TwoFactorSettingResult Validate(TwoFactorSetting input, IEnumerable<string> knownRoles);

        Task<TwoFactorSettingResult> SaveAsync(TwoFactorSetting input, IEnumerable<string> knownRoles, string user);
    }
}
