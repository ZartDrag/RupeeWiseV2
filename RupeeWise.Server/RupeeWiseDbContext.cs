using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;

namespace RupeeWise.Server
{
    public class RupeeWiseDbContext : DbContext
    {
        public RupeeWiseDbContext(DbContextOptions<RupeeWiseDbContext> options) : base(options) { }

        public DbSet<CardMaster> CardMasters { get; set; }
        public DbSet<BankMaster> BankMasters { get; set; }
        public DbSet<ExpenseGroupMaster> ExpenseGroupMasters { get; set; }
        public DbSet<CashMaster> CashMasters { get; set; }
    }
}
