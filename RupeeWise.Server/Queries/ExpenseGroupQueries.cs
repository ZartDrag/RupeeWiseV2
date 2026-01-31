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
            List<ExpenseGroupInfo> expenseGroupInfo = await repository.GetExpenseGroupMasterQueryable().Select(e => e.GetAsExpenseGroupInfo()).ToListAsync();
            return expenseGroupInfo;
        }
    }
}
