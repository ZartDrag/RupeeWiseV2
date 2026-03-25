using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface IExpenseCommands
    {
        Task<int> AddExpenseInfoAsync(ExpenseInfo expenseInfo);
        Task DeleteExpenseInfoAsync(int expenseId, bool updateAmount);
    }
}
