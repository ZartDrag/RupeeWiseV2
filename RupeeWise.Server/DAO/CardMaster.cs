using RupeeWise.Server.DTO;

namespace RupeeWise.Server.DAO
{
    public class CardMaster
    {
        public CardMaster() { }

        public CardMaster(CardInfo cardInfo)
        {
            Id = cardInfo.Id;
            Name = cardInfo.Name!;
            Limit = (double)cardInfo.Limit!;
        }

        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public double Limit { get; set; }

        public CardInfo GetAsCardInfo()
        {
            return new CardInfo
            {
                Id = Id,
                Name = Name,
                Limit = Limit
            };
        }
    }
}
