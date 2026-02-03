using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;
using System.Dynamic;


namespace RupeeWise.Server.Queries
{
    public class BankQueries(IRepository repository, ILogger<BankQueries> logger) : IBankQueries
    {
        public async Task<List<BankInfo>> GetAllBanksInfoAsync()
        {
            logger.LogDebug("GetAllBanksInfoAsync Called");
            List<BankInfo> bankInfo = await repository.GetBankMasterQueryable().Select(b => new BankInfo(b)).ToListAsync();
            logger.LogDebug("Fetched {Count} enteries from the DB", bankInfo.Count);
            return bankInfo;
        }

        public async Task<BankInfo> GetBankInfoAsync(string accountNumber)
        {
            logger.LogDebug("GetBankInfoAsync Called");
            BankMaster? bankMaster = await repository.GetBankMasterQueryable().Where(b=> b.AccountNumber == accountNumber).FirstOrDefaultAsync();
            if(bankMaster == null)
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"GetBankInfoAsync: Bank with the accountNumber '{accountNumber}' doest exists");
            }
            BankInfo bankInfo = new BankInfo(bankMaster);
            logger.LogDebug("Fetched {@bankInfo} enteries from the DB", bankInfo);
            return bankInfo;
        }
    }
}
