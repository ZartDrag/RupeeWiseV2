using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class CardInfo
    {
        [Required]
        public string? Name { get; set; }

        [Required]
        public double? Limit { get; set; }
    }
}
