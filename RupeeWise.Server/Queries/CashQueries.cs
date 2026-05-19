using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Queries
{
    public class CashQueries(IRepository repository) : ICashQueries
    {
        public async Task<List<CashInfo>> GetCashInfoAsync()
        {
            List<CashInfo> cashInfo = await repository.GetCashMasterQueryable().Select(c => new CashInfo(c)).ToListAsync();
            return cashInfo;
        }
    }
}
