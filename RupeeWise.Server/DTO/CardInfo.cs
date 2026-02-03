using RupeeWise.Server.DAO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class CardInfo
    {
        public CardInfo() { }

        public CardInfo(CardMaster cardMaster) 
        {
            CardNumber = cardMaster.CardNumber;
            Name = cardMaster.Name;
            Limit = cardMaster.Limit;
        }
        [Required]
        public string? CardNumber { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public double? Limit { get; set; }
    }
}
