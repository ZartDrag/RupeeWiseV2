using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Queries
{
    public class ExpenseGroupQueries(IRepository repository) : IExpenseGroupQueries
    {
        public async Task<List<ExpenseGroupInfo>> GetAllExpenseGroupsAsync()
        {
            List<ExpenseGroupInfo> expenseGroupInfo = await repository.GetExpenseGroupMasterQueryable().Select(e => new ExpenseGroupInfo(e)).ToListAsync();
            return expenseGroupInfo;
        }

        public async Task<Dictionary<int, string>> GetExpenseCategoriesAsync()
        {
            Dictionary<int, string> expenseCategories = await repository.GetExpenseGroupMasterQueryable().ToDictionaryAsync(e=> e.Id, e=> e.Name);
            return expenseCategories;
        }
    }
}
