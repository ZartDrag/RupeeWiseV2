using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class ExpenseCommands(IRepository repository, ICardCommands cardCommands, IBankCommands bankCommands, ICashCommands cashCommands ) : IExpenseCommands
    {
        public async Task<int> AddExpenseInfoAsync(ExpenseInfo expenseInfo)
        {
            ExpenseMaster newExpense = new ExpenseMaster(expenseInfo);
            await repository.InsertExpenseInfoAsync(newExpense);
            
            await (expenseInfo.PaymentMethod switch
            {
                PaymentMethod.Card => HandleCardExpense(expenseInfo),
                PaymentMethod.Bank => HandleBankExpense(expenseInfo),
                _ => HandleCashExpense(expenseInfo)
            });

            await repository.SaveAsync();
            return newExpense.Id;
        }

        public async Task HandleCardExpense(ExpenseInfo expenseInfo)
        {
            if (expenseInfo.ExpenseAction == ExpenseAction.credit)
            {
                await cardCommands.CardRepaymentAsync(expenseInfo.PaymentId!.Value, (double)expenseInfo.Amount!);
            }
            else
            {
                await cardCommands.ConsumeCardLimitAsync(expenseInfo.PaymentId!.Value, (double)expenseInfo.Amount!);
            }
        }

        public async Task HandleBankExpense(ExpenseInfo expenseInfo)
        {
            if (expenseInfo.ExpenseAction == ExpenseAction.credit)
            {
                await bankCommands.DepositBankAmountAsync(expenseInfo.PaymentId!.Value, (double)expenseInfo.Amount!);
            }
            else
            {
                await bankCommands.WithdrawBankAmountAsync(expenseInfo.PaymentId!.Value, (double)expenseInfo.Amount!);
            }
        }
        public async Task HandleCashExpense(ExpenseInfo expenseInfo)
        {
            CashRequest cashReq = new CashRequest
            {
                Id = expenseInfo.PaymentId,
                Amount = (double)expenseInfo.Amount!
            };

            if (expenseInfo.ExpenseAction == ExpenseAction.credit)
            {
                await cashCommands.AddCashAsync(cashReq, false);
            }
            else
            {
                await cashCommands.DeductCashAsync(cashReq, false);
            }
        }
    }
}
