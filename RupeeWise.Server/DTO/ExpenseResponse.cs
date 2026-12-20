using RupeeWise.Server.DAO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class ExpenseResponse
    {
        public ExpenseResponse() { }

        public ExpenseResponse(ExpenseMaster expenseMaster)
        {
            Id = expenseMaster.Id;
            Name = expenseMaster.Name;
            Amount = expenseMaster.Amount;
            Date = expenseMaster.Date;
            ExpenseAction = expenseMaster.ExpenseAction.ToString();
            PaymentMethod = expenseMaster.PaymentMethod.ToString();
            Payment = expenseMaster.Payment;
            ExpenseGroup = expenseMaster.ExpenseGroup;
        }
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal? Amount { get; set; }
        public DateOnly? Date { get; set; }
        public string? ExpenseAction { get; set; }
        public string? PaymentMethod { get; set; }
        public object? Payment { get; set; }
        public ExpenseGroupMaster? ExpenseGroup { get; set; }
    }
}
