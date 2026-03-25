using RupeeWise.Server.DAO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class ExpenseInfo
    {
        public ExpenseInfo() { }
        public ExpenseInfo(ExpenseMaster expenseMaster)
        {
            Name = expenseMaster.Name;
            Amount = expenseMaster.Amount;
            Date = expenseMaster.Date;
            ExpenseAction = expenseMaster.ExpenseAction;
            PaymentMethod = expenseMaster.PaymentMethod;
            PaymentId = expenseMaster.PaymentId;
            ExpenseGroupId = expenseMaster.ExpenseGroupId;
        }
        [Required]
        public string Name { get; set; } = string.Empty;
        [Required]
        public decimal? Amount { get; set; }
        [Required]
        public DateOnly? Date { get; set; }
        [Required]
        public ExpenseAction? ExpenseAction { get; set; } 
        [Required]
        public PaymentMethod? PaymentMethod { get; set; }
        [Required]
        public int? PaymentId { get; set; }
        [Required]
        public int? ExpenseGroupId { get; set; }
    }
}
