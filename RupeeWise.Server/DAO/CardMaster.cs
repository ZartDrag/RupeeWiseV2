using RupeeWise.Server.DTO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DAO
{
    public class CardMaster : PaymentMaster
    {
        public CardMaster() { }

        public CardMaster(CardInfo cardInfo)
        {
            CardNumber = cardInfo.CardNumber!;
            Name = cardInfo.Name!;
            Limit = (double)cardInfo.Limit!;
            BillingCycle = (int)cardInfo.BillingCycle!;
            AvailableLimit = cardInfo.AvailableLimit ?? (double)cardInfo.Limit!;
        }

        public string CardNumber { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public double Limit { get; set; }
        public int BillingCycle { get; set; }
        [Required]
        public double AvailableLimit { get; set; }

    }
}
