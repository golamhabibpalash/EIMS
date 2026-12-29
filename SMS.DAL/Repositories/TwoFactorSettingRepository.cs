using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities.Security;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public class TwoFactorSettingRepository : Repository<TwoFactorSetting>, ITwoFactorSettingRepository
    {
        public TwoFactorSettingRepository(ApplicationDbContext context) : base(context)
        {
        }

        public Task<TwoFactorSetting> GetSettingAsync() =>
            _context.TwoFactorSettings.OrderBy(s => s.Id).FirstOrDefaultAsync();

        public Task<TwoFactorSetting> GetSettingForUpdateAsync() =>
            _context.TwoFactorSettings.AsTracking().OrderBy(s => s.Id).FirstOrDefaultAsync();

        public void AddSetting(TwoFactorSetting setting) => _context.TwoFactorSettings.Add(setting);

        public Task SaveChangesAsync() => _context.SaveChangesAsync();
    }
}
