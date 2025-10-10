using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class CardInfo
    {
        public int Id { get; set; }
        [Required]
        public string? Name { get; set; }

        [Required]
        public double? Limit { get; set; }
    }
}
