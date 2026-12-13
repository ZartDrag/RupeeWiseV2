 using Microsoft.EntityFrameworkCore;
using Gateway.DAO;

namespace Gateway
{
    public class GatewayDbContext : DbContext
    {
        public GatewayDbContext(DbContextOptions<GatewayDbContext> options) : base(options) { }

        public DbSet<UserMaster> UserMasters { get; set; }
    }
}
