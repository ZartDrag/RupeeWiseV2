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
            BillingCycle = cardMaster.BillingCycle;
            AvailableLimit = cardMaster.AvailableLimit;
        }
        [Required]
        public string? CardNumber { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public double? Limit { get; set; }
        [Required]
        public int? BillingCycle { get; set; } // todo: Update to datetime
        public double? AvailableLimit { get; set; }
    }
}
