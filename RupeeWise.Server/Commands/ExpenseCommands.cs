using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class ExpenseCommands(IRepository repository) : IExpenseCommands
    {
        public async Task<int> AddExpenseInfoAsync(ExpenseInfo expenseInfo)
        {
            ExpenseMaster newExpense = new ExpenseMaster(expenseInfo);
            await repository.InsertExpenseInfoAsync(newExpense);
            await repository.SaveAsync();
            return newExpense.Id;
        }
    }
}
