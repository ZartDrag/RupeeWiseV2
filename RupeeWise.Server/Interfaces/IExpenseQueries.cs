using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface IExpenseQueries
    {
        Task<List<ExpenseResponse>> GetAllExpensesInfoAsync();
        Task<List<ExpenseResponse>> GetBankExpensesInfoAsync();
        Dictionary<string, int> GetPaymentMethodTypes();
    }
}
