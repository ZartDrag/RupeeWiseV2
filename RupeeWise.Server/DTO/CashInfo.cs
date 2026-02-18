using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class CashInfo
    {
        [Required]
        public double? Amount { get; set; }
    }
}
