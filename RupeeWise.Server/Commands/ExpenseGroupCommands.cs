using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class ExpenseGroupCommands(IRepository repository, ILogger<ExpenseGroupCommands> logger) : IExpenseGroupCommands
    {
        public async Task<int> AddUpdateExpenseGroupAsync(ExpenseGroupInfo expenseGroupInfo)
        {
            ExpenseGroupMaster? expenseGroup = await repository.GetTrackedExpenseGroupMasterQueryable().Where(e => e.Name == expenseGroupInfo.Name).FirstOrDefaultAsync();
            if (expenseGroup == null)
            {
                ExpenseGroupMaster newExpenseGroup = new ExpenseGroupMaster(expenseGroupInfo);
                List<ExpenseGroupMaster> expenseGroups = new List<ExpenseGroupMaster> { newExpenseGroup };
                await AddExpenseGroupsAsync(expenseGroups);
                return newExpenseGroup.Id;
            }

            expenseGroup.Limit = expenseGroupInfo.Limit?? 0;
            expenseGroup.Category = expenseGroupInfo.Category?? String.Empty;
            await repository.SaveAsync();
            return expenseGroup.Id;
        }

        private async Task AddExpenseGroupsAsync(List<ExpenseGroupMaster> expenseGroups)
        {
            await repository.InsertExpenseGroupsInfoAsync(expenseGroups);
            await repository.SaveAsync();
        }

        public async Task DeleteExpenseGroupInfoAsync(int expenseGroupId)
        {
            await repository.DeleteExpenseGroupAsync(expenseGroupId);
        }
    }
}
