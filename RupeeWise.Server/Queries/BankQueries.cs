using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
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

        public async Task<BankInfo?> GetBankInfoAsync(string AccountNumber)
        {
            logger.LogDebug("GetBankInfoAsync Called");
            BankInfo? bankInfo = (await repository.GetBankMasterQueryable().Where(b=> b.AccountNumber == AccountNumber).FirstOrDefaultAsync())?.GetAsBankInfo();
            logger.LogDebug("Fetched {@bankInfo} enteries from the DB", bankInfo);
            return bankInfo;
        }
    }
}
