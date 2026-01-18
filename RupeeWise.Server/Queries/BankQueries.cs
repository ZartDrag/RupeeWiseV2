using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;


namespace RupeeWise.Server.Queries
{
    public class BankQueries(IRepository repository, ILogger<BankQueries> logger) : IBankQueries
    {
        public async Task<List<BankInfo>> GetAllBanksInfoAsync()
        {
            logger.LogDebug("GetAllBanksInfoAsync Called");
            List<BankInfo> bankInfo = await repository.GetBankMasterQueryable().Select(b => b.GetAsBankInfo()).ToListAsync();
            logger.LogDebug("Fetched {Count} enteries from the DB", bankInfo.Count);
            return bankInfo;
        }
    }
}
