using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;
using static RupeeWise.Server.DTO.BankRequests;

namespace RupeeWise.Server.Commands
{
    public class CashCommands(IRepository repository) : ICashCommands
    {
        public async Task<int> AddCashInfoAsync(CashInfo cashInfo)
        {
            CashMaster newCash = new CashMaster(cashInfo);
            await repository.InsertCashInfoAsync(newCash);
            await repository.SaveAsync();
            return newCash.Id;
        }

        public async Task DeleteCashInfoAsync(int cashId)
        {
            CashMaster? cash = await repository.FindCashAsync(cashId);
            if (cash != null)
            {
                repository.RemoveCash(cash);
                await repository.SaveAsync();               
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"DeleteCashInfoAsync: Cash with '{cashId}' cashId doest exists");
            }
           
        }

        public async Task<double> AddCashAsync(CashRequest cashRequest, bool saveChanges = true)
        {
            CashMaster? cashMaster = await repository.GetTrackedCashMasterQueryable().Where(c => c.Id == cashRequest.Id).FirstOrDefaultAsync();
            if(cashMaster != null)
            {
                cashMaster.Amount += (double)cashRequest.Amount!;
                if(saveChanges)
                {
                    await repository.SaveAsync();
                }
                return cashMaster.Amount;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"AddCashAsync: Card with the '{cashRequest.Id}' cash ID doest exists");
            }
        }

        public async Task<double> DeductCashAsync(CashRequest cashRequest, bool saveChanges = true)
        {
            CashMaster? cashMaster = await repository.GetTrackedCashMasterQueryable().Where(c => c.Id == cashRequest.Id).FirstOrDefaultAsync();
            if (cashMaster != null)
            {
                cashMaster.Amount -= (double)cashRequest.Amount!;
                if (saveChanges)
                {
                    await repository.SaveAsync();
                }
                return cashMaster.Amount;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"DeductCashAsync: Card with the '{cashRequest.Id}' cash ID doest exists");
            }
        }
    }
}
