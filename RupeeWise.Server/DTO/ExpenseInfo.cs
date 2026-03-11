using RupeeWise.Server.DAO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class ExpenseInfo
    {
        [Required]
        public string Name { get; set; } = string.Empty;
        [Required]
        public decimal? Amount { get; set; }
        [Required]
        public DateOnly? Date { get; set; }
        [Required]
        public string Action { get; set; } = string.Empty;
        [Required]
        public PaymentMethod? PaymentMethod { get; set; }
        [Required]
        public int? PaymentId { get; set; }
        [Required]
        public int? ExpenseGroupId { get; set; }
    }
}
