using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface IExpenseGroupQueries
    {
        Task<List<ExpenseGroupInfo>> GetAllExpenseGroupsAsync();
        Task<Dictionary<int, string>> GetExpenseCategoriesAsync();
    }
}
