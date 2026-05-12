using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface IExpenseQueries
    {
        Task<List<ExpenseResponse>> GetAllExpensesInfoAsync();
        Task<List<ExpenseResponse>> GetBankExpensesInfoAsync();
        Task<List<ExpenseResponse>> GetCardExpensesInfoAsync();
        Task<List<ExpenseResponse>> GetCashExpensesInfoAsync();
        Dictionary<string, int> GetPaymentMethodTypes();
        Task<Dictionary<int, string>> GetPaymentSourcesAsync(PaymentMethod paymentMethod);
    }
}
