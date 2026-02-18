using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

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
            await repository.DeleteCashAsync(cashId);
        }
    }
}
