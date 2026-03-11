using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class ExpenseCommands(IRepository repository, ICardCommands cardCommands) : IExpenseCommands
    {
        public async Task<int> AddExpenseInfoAsync(ExpenseInfo expenseInfo)
        {
            ExpenseMaster newExpense = new ExpenseMaster(expenseInfo);
            await repository.InsertExpenseInfoAsync(newExpense);
            if (expenseInfo.PaymentMethod == PaymentMethod.Card)
            {
                if(expenseInfo.ExpenseAction == ExpenseAction.credit)
                {
                    await cardCommands.CardRepaymentAsync((int)expenseInfo.PaymentId!, (double)expenseInfo.Amount!);
                }
                else
                {
                    await cardCommands.ConsumeCardLimitAsync((int)expenseInfo.PaymentId!, (double)expenseInfo.Amount!);
                }
            }
            await repository.SaveAsync();
            return newExpense.Id;
        }
    }
}
