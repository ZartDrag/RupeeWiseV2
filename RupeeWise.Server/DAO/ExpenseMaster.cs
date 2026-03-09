using System.ComponentModel.DataAnnotations;
namespace RupeeWise.Server.DAO
{
    public class ExpenseMaster
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateOnly Date { get; set; }
        public string Action { get; set; } = string.Empty;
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
}
