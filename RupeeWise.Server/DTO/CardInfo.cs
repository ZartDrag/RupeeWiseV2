using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class CardInfo
    {
        [Required]
        public string? CardNumber { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public double? Limit { get; set; }
    }
}
