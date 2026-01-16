using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class BankInfo
    {
        [Required]
        public string? AccountNumber { get; set; }
        [Required]
        public string? BankName { get; set; }
        public double? Balance { get; set; }
    }
}
