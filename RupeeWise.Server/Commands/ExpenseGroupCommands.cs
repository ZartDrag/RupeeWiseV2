using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Migrations;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class ExpenseGroupCommands(IRepository repository, IReadOnlyList<ExpenseGroupInfo> defaultExpenseGroups) : IExpenseGroupCommands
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

            expenseGroup.Limit = expenseGroupInfo.Limit?? 0;
            expenseGroup.Category = expenseGroupInfo.Category?? String.Empty;
            await repository.SaveAsync();
            return expenseGroup.Id;
        }

        public async Task AddDefaultExpenseGroupsAsync()
        {
            List<string> existingExpenseGroups = await repository.GetExpenseGroupMasterQueryable().Select(e => e.Name.ToLower()).ToListAsync();

            List<ExpenseGroupMaster> newExpenseGroups = defaultExpenseGroups.Where(e => !existingExpenseGroups.Contains(e.Name!.ToLower())).Select(e=> new ExpenseGroupMaster(e)).ToList();
            await repository.InsertExpenseGroupsInfoAsync(newExpenseGroups);
            await repository.SaveAsync();
        }


        public async Task DeleteExpenseGroupInfoAsync(string expenseGroupName)
        {
            await repository.DeleteExpenseGroupAsync(expenseGroupName);
        }
    }
}
