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
        public DbSet<PaymentMaster> PaymentMasters { get; set; }
        public DbSet<ExpenseMaster> ExpenseMasters {  get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PaymentMaster>().ToTable("PaymentMasters");
            modelBuilder.Entity<BankMaster>().ToTable("BankMasters");
            modelBuilder.Entity<CardMaster>().ToTable("CardMasters");
            modelBuilder.Entity<CashMaster>().ToTable("CashMasters");
        }
    }
}
