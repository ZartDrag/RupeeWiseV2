using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class CardRepayRequest
    {
        [Required]
        public string? CardNumber { get; set; }
        [Required]
        public double? RepaymentAmount { get; set; }
    }
}
