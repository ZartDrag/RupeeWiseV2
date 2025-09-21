using RupeeWise.Server.DAO;

namespace RupeeWise.Server.Repository
{
    public class Repository : IRepository
    {
        public Task InsertCardInfo(CardMaster cardInfo)
        {
            return Task.CompletedTask;
        }
    }
}
