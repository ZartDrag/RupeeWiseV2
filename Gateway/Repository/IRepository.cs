using Gateway.DAO;

namespace Gateway.Repository
{
    public interface IRepository
    {
        
        Task SaveAsync();

        Task InsertUserInfoAsync(UserMaster userInfo);

        IQueryable<UserMaster> GetUserMasterQueryable();

        IQueryable<UserMaster> GetTrackedUserMasterQueryable();

        Task DeleteUserAsync(int userId);
    }
}
