using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class ExpenseGroupCommands(IRepository repository, IBootstrapCommands bootstrapCommands) : IExpenseGroupCommands
    {
        public async Task<int> AddUpdateExpenseGroupAsync(ExpenseGroupInfo expenseGroupInfo)
        {
            ExpenseGroupMaster? expenseGroup = await repository.GetTrackedExpenseGroupMasterQueryable().Where(e => e.Name == expenseGroupInfo.Name).FirstOrDefaultAsync();
            if (expenseGroup == null)
            {
                ExpenseGroupMaster newExpenseGroup = new ExpenseGroupMaster(expenseGroupInfo);
                List<ExpenseGroupMaster> expenseGroups = new List<ExpenseGroupMaster> { newExpenseGroup };
                await repository.InsertExpenseGroupsInfoAsync(expenseGroups);
                await repository.SaveAsync();
                return newExpenseGroup.Id;
            }

            expenseGroup.Limit = expenseGroupInfo.Limit;
            expenseGroup.Category = expenseGroupInfo.Category?? String.Empty;
            await repository.SaveAsync();
            return expenseGroup.Id;
        }

        public Task AddDefaultExpenseGroupsAsync()
        {
            return bootstrapCommands.BootstrapAsync();
        }

        public async Task DeleteExpenseGroupInfoAsync(string expenseGroupName)
        {
            await repository.DeleteExpenseGroupAsync(expenseGroupName);
        }
    }
}
