using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class ExpenseGroupInfo
    {
        [Required]
        public string? Name { get; set; }
        public double? Limit { get; set; }
        [Required]
        public string? Category { get; set; }
    }
}
