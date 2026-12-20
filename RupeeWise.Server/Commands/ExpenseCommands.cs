using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;
using System.Net;

namespace RupeeWise.Server.Commands
{
    public class ExpenseCommands(IRepository repository, ICardCommands cardCommands, IBankCommands bankCommands, ICashCommands cashCommands ) : IExpenseCommands
    {
        public Task<int> AddExpenseInfoAsync(ExpenseInfo expenseInfo)
        {
            return repository.ExecuteInTransactionAsync(async () =>
            {
                await EnsureOwnedSourcesAsync(expenseInfo);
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
            });
        }

        public Task DeleteExpenseInfoAsync(int expenseId, bool updateAmount)
        {
            return repository.ExecuteInTransactionAsync(async () =>
            {
                if (updateAmount == true)
                {
                    ExpenseMaster? expense = await repository.GetTrackedExpenseMasterQueryable().Where(e => e.Id == expenseId).FirstOrDefaultAsync();
                    if (expense != null)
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
                        throw new RupeeWiseException(HttpStatusCode.BadRequest, $"DeleteExpenseInfoAsync: Expense with the '{expenseId}' expenseId doest exists");
                    }
                }
                else
                {
                    await repository.DeleteExpenseAsync(expenseId);
                }
            });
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

        private async Task EnsureOwnedSourcesAsync(ExpenseInfo expenseInfo)
        {
            if (expenseInfo.PaymentId is null || expenseInfo.ExpenseGroupId is null || expenseInfo.PaymentMethod is null)
            {
                throw new RupeeWiseException(HttpStatusCode.BadRequest, "AddExpenseInfoAsync: Payment and expense group are required.");
            }

            int paymentId = expenseInfo.PaymentId.Value;
            bool paymentOwned = await (expenseInfo.PaymentMethod.Value switch
            {
                PaymentMethod.Card => repository.GetCardMasterQueryable().AnyAsync(card => card.Id == paymentId),
                PaymentMethod.Bank => repository.GetBankMasterQueryable().AnyAsync(bank => bank.Id == paymentId),
                PaymentMethod.Cash => repository.GetCashMasterQueryable().AnyAsync(cash => cash.Id == paymentId),
                _ => Task.FromResult(false)
            });

            if (!paymentOwned)
            {
                throw new RupeeWiseException(HttpStatusCode.BadRequest, $"AddExpenseInfoAsync: Payment with the '{paymentId}' paymentId does not exist");
            }

            int groupId = expenseInfo.ExpenseGroupId.Value;
            bool groupOwned = await repository.GetExpenseGroupMasterQueryable().AnyAsync(group => group.Id == groupId);
            if (!groupOwned)
            {
                throw new RupeeWiseException(HttpStatusCode.BadRequest, $"AddExpenseInfoAsync: Expense group with the '{groupId}' expenseGroupId does not exist");
            }
        }
    }
}
