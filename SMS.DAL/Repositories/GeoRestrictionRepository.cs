using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities.Security;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public class GeoRestrictionRepository : Repository<GeoRestrictionSetting>, IGeoRestrictionRepository
    {
        public GeoRestrictionRepository(ApplicationDbContext context) : base(context)
        {
        }

        public Task<GeoRestrictionSetting> GetSettingAsync() =>
            _context.GeoRestrictionSettings.OrderBy(s => s.Id).FirstOrDefaultAsync();

        public Task<GeoRestrictionSetting> GetSettingForUpdateAsync() =>
            _context.GeoRestrictionSettings.AsTracking().OrderBy(s => s.Id).FirstOrDefaultAsync();

        public void AddSetting(GeoRestrictionSetting setting) => _context.GeoRestrictionSettings.Add(setting);

        public Task SaveChangesAsync() => _context.SaveChangesAsync();
    }
}
