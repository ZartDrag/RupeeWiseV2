using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class CashRequest
    {
        [Required]
        public int? Id { get; set; }
        [Required]
        public double? Amount { get; set; }
    }
}
