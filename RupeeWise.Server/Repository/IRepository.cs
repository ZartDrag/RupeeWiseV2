using RupeeWise.Server.DAO;

namespace RupeeWise.Server.Repository
{
    public interface IRepository
    {
        Task InsertCardInfo(CardMaster cardInfo);
    }
}
