using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Queries
{
    public class ExpenseQueries(IRepository repository) : IExpenseQueries
    {
        public async Task<List<ExpenseResponse>> GetAllExpensesInfoAsync()
        {
            List<ExpenseResponse> expenseInfo = await repository.GetExpenseMasterQueryable().Include(e => e.ExpenseGroup).Include(e => e.Payment).Select(e => new ExpenseResponse(e)).ToListAsync();
            return expenseInfo;
        }

        public async Task<List<ExpenseResponse>> GetBankExpensesInfoAsync()
        {
            List<ExpenseResponse> expenseInfo = await repository.GetExpenseMasterQueryable().Where(e => e.PaymentMethod == PaymentMethod.Bank).Include(e => e.ExpenseGroup).Include(e => e.Payment).Select(e => new ExpenseResponse(e)).ToListAsync();
            return expenseInfo;
        }
        public async Task<List<ExpenseResponse>> GetCardExpensesInfoAsync()
        {
            List<ExpenseResponse> expenseInfo = await repository.GetExpenseMasterQueryable().Where(e => e.PaymentMethod == PaymentMethod.Card).Include(e => e.ExpenseGroup).Include(e => e.Payment).Select(e => new ExpenseResponse(e)).ToListAsync();
            return expenseInfo;
        }
        public async Task<List<ExpenseResponse>> GetCashExpensesInfoAsync()
        {
            List<ExpenseResponse> expenseInfo = await repository.GetExpenseMasterQueryable().Where(e => e.PaymentMethod == PaymentMethod.Cash).Include(e => e.ExpenseGroup).Include(e => e.Payment).Select(e => new ExpenseResponse(e)).ToListAsync();
            return expenseInfo;
        }
        public Dictionary<string, int> GetPaymentMethodTypes()
        {
            Dictionary<string, int> paymentMethods = Enum.GetValues<PaymentMethod>().ToDictionary(e => e.ToString(), e => (int)e);
            return paymentMethods;
        }
    }
}
