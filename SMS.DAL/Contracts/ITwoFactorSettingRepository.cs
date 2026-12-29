using SMS.DAL.Contracts.Base;
using SMS.Entities.Security;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    public interface ITwoFactorSettingRepository : IRepository<TwoFactorSetting>
    {
        Task<TwoFactorSetting> GetSettingAsync();
        Task<TwoFactorSetting> GetSettingForUpdateAsync();
        void AddSetting(TwoFactorSetting setting);
        Task SaveChangesAsync();
    }
}
