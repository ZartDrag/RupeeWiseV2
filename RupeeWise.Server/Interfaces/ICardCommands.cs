using RupeeWise.Server.DAO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICardCommands
    {
        Task AddCardInfo(CardMaster cardInfo);
    }
}
