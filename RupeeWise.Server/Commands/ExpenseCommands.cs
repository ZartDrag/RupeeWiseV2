using Microsoft.EntityFrameworkCore;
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

        public async Task DeleteExpenseInfoAsync(int expenseId, bool updateAmount)
        {
            if(updateAmount == true)
            {
                ExpenseMaster? expense = await repository.GetTrackedExpenseMasterQueryable().Where(e => e.Id == expenseId).FirstOrDefaultAsync();
                if(expense != null)
                {
                    repository.RemoveExpense(expense);

                    await (expense.PaymentMethod switch
                    {
                        PaymentMethod.Card => HandleCardExpense(new ExpenseInfo(expense), true),
                        PaymentMethod.Bank => HandleBankExpense(new ExpenseInfo(expense), true),
                        _ => HandleCashExpense(new ExpenseInfo(expense), true)
                    });

                    await repository.SaveAsync();
                }
                else
                {
                    throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"DeleteExpenseInfoAsync: Expense with the '{expenseId}' expenseId doest exists");
                }
            }
            else
            {
                await repository.DeleteExpenseAsync(expenseId);
            }
            
        }

        public async Task HandleCardExpense(ExpenseInfo expenseInfo, bool isExpenseDeleted = false)
        {
            if ((expenseInfo.ExpenseAction == ExpenseAction.credit && !isExpenseDeleted) || (expenseInfo.ExpenseAction == ExpenseAction.debit && isExpenseDeleted))
            {
                await cardCommands.CardRepaymentAsync(expenseInfo.PaymentId!.Value, (double)expenseInfo.Amount!);
            }
            else
            {
                await cardCommands.ConsumeCardLimitAsync(expenseInfo.PaymentId!.Value, (double)expenseInfo.Amount!);
            }
        }

        public async Task HandleBankExpense(ExpenseInfo expenseInfo, bool isExpenseDeleted = false)
        {
            if ((expenseInfo.ExpenseAction == ExpenseAction.credit && !isExpenseDeleted) || (expenseInfo.ExpenseAction == ExpenseAction.debit && isExpenseDeleted))
            {
                await bankCommands.DepositBankAmountAsync(expenseInfo.PaymentId!.Value, (double)expenseInfo.Amount!);
            }
            else
            {
                await bankCommands.WithdrawBankAmountAsync(expenseInfo.PaymentId!.Value, (double)expenseInfo.Amount!);
            }
        }
        public async Task HandleCashExpense(ExpenseInfo expenseInfo, bool isExpenseDeleted = false)
        {
            CashRequest cashReq = new CashRequest
            {
                Id = expenseInfo.PaymentId,
                Amount = (double)expenseInfo.Amount!
            };

            if ((expenseInfo.ExpenseAction == ExpenseAction.credit && !isExpenseDeleted) || (expenseInfo.ExpenseAction == ExpenseAction.debit && isExpenseDeleted))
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
