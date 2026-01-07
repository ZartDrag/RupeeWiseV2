using Gateway.DAO;
using Microsoft.EntityFrameworkCore;
using Gateway;


namespace Gateway.Repository
{
    public class Repository(GatewayDbContext _dbContext) : IRepository
    {
        public Task SaveAsync()
        {
            return _dbContext.SaveChangesAsync();
        }

        public IQueryable<UserMaster> GetUserMasterQueryable()
        {
            return _dbContext.UserMasters.AsNoTracking();
        }

        public IQueryable<UserMaster> GetTrackedUserMasterQueryable()
        {
            return _dbContext.UserMasters;
        }

        public async Task InsertUserInfoAsync(UserMaster userInfo)
        {
            await _dbContext.UserMasters.AddAsync(userInfo);
        }

        public async Task DeleteUserAsync(int userId)
        {
            await _dbContext.UserMasters.Where(u => u.Id == userId).ExecuteDeleteAsync();
        }
    }
}
