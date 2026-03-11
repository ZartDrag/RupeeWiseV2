using RupeeWise.Server.DTO;
using System.ComponentModel.DataAnnotations;
namespace RupeeWise.Server.DAO
{
    public class ExpenseMaster
    {
        public ExpenseMaster() { }
        public ExpenseMaster(ExpenseInfo expenseInfo)
        {
            Name = expenseInfo.Name;
            Amount = (int)expenseInfo.Amount!;
            Date = (DateOnly)expenseInfo.Date!;
            ExpenseAction = (ExpenseAction)expenseInfo.ExpenseAction!;
            PaymentMethod = (PaymentMethod)expenseInfo.PaymentMethod!;
            PaymentId = (int)expenseInfo.PaymentId!;
            ExpenseGroupId = (int)expenseInfo.ExpenseGroupId!;
        }
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateOnly Date { get; set; }
        public ExpenseAction ExpenseAction { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public int PaymentId { get; set; }
        public PaymentMaster? Payment { get; set; }
        public int ExpenseGroupId { get; set; }
        public ExpenseGroupMaster? ExpenseGroup {  get; set; }

    }

    public enum PaymentMethod
    {
        Card = 1,
        Bank = 2,
        Cash = 3
    }

    public enum ExpenseAction
    {
        credit = 1,
        debit = 2
    }
}
