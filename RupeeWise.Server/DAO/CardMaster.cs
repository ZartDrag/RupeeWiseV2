using RupeeWise.Server.DTO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DAO
{
    public class CardMaster
    {
        public CardMaster() { }

        public CardMaster(CardInfo cardInfo)
        {
            CardNumber = cardInfo.CardNumber!;
            Name = cardInfo.Name!;
            Limit = (double)cardInfo.Limit!;
        }

        [Key]
        public string CardNumber { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public double Limit { get; set; }

        public CardInfo GetAsCardInfo()
        {
            return new CardInfo
            {
                CardNumber = CardNumber,
                Name = Name,
                Limit = Limit
            };
        }
    }
}
