using RupeeWise.Server.DAO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class ExpenseResponse
    {
        public ExpenseResponse() { }

        public ExpenseResponse(ExpenseMaster expenseMaster)
        {
            Name = expenseMaster.Name;
            Amount = expenseMaster.Amount;
            Date = expenseMaster.Date;
            ExpenseAction = expenseMaster.ExpenseAction;
            PaymentId = expenseMaster.PaymentId;
            Payment = expenseMaster.Payment;
            ExpenseGroupId = expenseMaster.ExpenseGroupId;
            ExpenseGroup = expenseMaster.ExpenseGroup;
        }
        public string Name { get; set; } = string.Empty;
        public decimal? Amount { get; set; }
        public DateOnly? Date { get; set; }
        public ExpenseAction? ExpenseAction { get; set; }
        public int? PaymentId { get; set; }
        public object? Payment { get; set; }
        public int? ExpenseGroupId { get; set; }
        public ExpenseGroupMaster? ExpenseGroup { get; set; }
    }
}
