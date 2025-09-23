using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICardCommands
    {
        Task AddCardInfo(CardInfo cardInfo);
    }
}
