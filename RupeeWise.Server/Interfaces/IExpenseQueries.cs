using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface IExpenseQueries
    {
        Task<List<ExpenseResponse>> GetAllExpensesInfoAsync();
        Dictionary<string, int> GetPaymentMethodTypes();
    }
}
