using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RupeeWise.Server.Auth;
using RupeeWise.Server.DAO;
using System.Net;

namespace RupeeWise.Server
{
    public class RupeeWiseDbContext : DbContext
    {
        private readonly ICurrentUserService _currentUser;

        public RupeeWiseDbContext(DbContextOptions<RupeeWiseDbContext> options, ICurrentUserService currentUser)
            : base(options)
        {
            _currentUser = currentUser;
        }

        public DbSet<CardMaster> CardMasters { get; set; }
        public DbSet<BankMaster> BankMasters { get; set; }
        public DbSet<ExpenseGroupMaster> ExpenseGroupMasters { get; set; }
        public DbSet<CashMaster> CashMasters { get; set; }
        public DbSet<PaymentMaster> PaymentMasters { get; set; }
        public DbSet<ExpenseMaster> ExpenseMasters { get; set; }
        public DbSet<UserOnboarding> UserOnboardings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PaymentMaster>(entity =>
            {
                entity.ToTable("PaymentMasters");
                entity.HasIndex(payment => payment.UserId);
                entity.HasQueryFilter(payment => payment.UserId == _currentUser.UserId);
            });

            modelBuilder.Entity<BankMaster>(entity =>
            {
                entity.ToTable("BankMasters");
                entity.Property<uint>("xmin").IsRowVersion();
            });

            modelBuilder.Entity<CardMaster>(entity =>
            {
                entity.ToTable("CardMasters");
                entity.Property<uint>("xmin").IsRowVersion();
            });

            modelBuilder.Entity<CashMaster>(entity =>
            {
                entity.ToTable("CashMasters");
                entity.Property<uint>("xmin").IsRowVersion();
            });

            modelBuilder.Entity<ExpenseMaster>(entity =>
            {
                entity.HasIndex(expense => expense.UserId);
                entity.HasQueryFilter(expense => expense.UserId == _currentUser.UserId);
            });

            modelBuilder.Entity<ExpenseGroupMaster>(entity =>
            {
                entity.HasIndex(group => group.UserId);
                entity.HasIndex(group => new { group.UserId, group.Name }).IsUnique();
                entity.HasQueryFilter(group => group.UserId == _currentUser.UserId);
            });

            modelBuilder.Entity<UserOnboarding>(entity =>
            {
                entity.ToTable("UserOnboarding");
                entity.HasKey(onboarding => onboarding.UserId);
                entity.HasQueryFilter(onboarding => onboarding.UserId == _currentUser.UserId);
            });
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (TestCommandInterceptor.Current is { } interceptor)
            {
                optionsBuilder.AddInterceptors(interceptor);
            }
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            StampUserIds();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            StampUserIds();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void StampUserIds()
        {
            // Request bodies have no UserId. Added rows take the token subject.
            var userId = _currentUser.UserId;
            foreach (var entry in ChangeTracker.Entries<IUserOwned>())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.UserId = userId;
                }
                else if (entry.State == EntityState.Modified && entry.Entity.UserId != userId)
                {
                    throw new RupeeWiseException(HttpStatusCode.BadRequest, "The record does not exist.");
                }
            }
        }
    }

    internal static class TestCommandInterceptor
    {
        // The test host assigns this to pause one balance update. Production leaves it null.
        public static DbCommandInterceptor? Current { get; set; }
    }
}
