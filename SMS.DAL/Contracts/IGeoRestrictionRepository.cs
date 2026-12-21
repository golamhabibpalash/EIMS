using SMS.DAL.Contracts.Base;
using SMS.Entities.Security;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    /// <summary>The country access settings row.</summary>
    public interface IGeoRestrictionRepository : IRepository<GeoRestrictionSetting>
    {
        Task<GeoRestrictionSetting> GetSettingAsync();
        Task<GeoRestrictionSetting> GetSettingForUpdateAsync();
        void AddSetting(GeoRestrictionSetting setting);
        Task SaveChangesAsync();
    }
}
