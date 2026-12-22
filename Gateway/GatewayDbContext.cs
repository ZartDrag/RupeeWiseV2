using Gateway.Auth;
using Gateway.Entitlements;
using Microsoft.EntityFrameworkCore;

namespace Gateway;

public class GatewayDbContext : DbContext
{
    public GatewayDbContext(DbContextOptions<GatewayDbContext> options) : base(options) { }

    public DbSet<AuthTicket> AuthTickets { get; set; }

    public DbSet<Product> Products { get; set; }

    public DbSet<UserProductEntitlement> UserProductEntitlements { get; set; }

    public DbSet<AuditEntry> AuditLog { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuthTicket>(entity =>
        {
            entity.HasKey(ticket => ticket.Key);
            entity.Property(ticket => ticket.Scheme).IsRequired();
            entity.Property(ticket => ticket.Value).IsRequired();
            entity.HasIndex(ticket => ticket.ExpiresUtc);
            entity.HasIndex(ticket => new { ticket.Scheme, ticket.UserId });
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(product => product.Id);
            entity.Property(product => product.Code).IsRequired().HasMaxLength(64);
            entity.Property(product => product.Name).IsRequired().HasMaxLength(128);
            entity.Property(product => product.KeycloakClientId).IsRequired().HasMaxLength(64);
            entity.HasIndex(product => product.Code).IsUnique();
            entity.HasData(new Product
            {
                Id = ProductCatalog.RupeeWiseId,
                Code = Product.RupeeWiseCode,
                Name = "RupeeWise",
                KeycloakClientId = Product.RupeeWiseCode,
                IsActive = true,
                CreatedAt = ProductCatalog.SeededAt
            });
        });

        modelBuilder.Entity<UserProductEntitlement>(entity =>
        {
            entity.ToTable("UserProductEntitlements", table =>
            {
                table.HasCheckConstraint(
                    "CK_UserProductEntitlements_Role",
                    "\"Role\" IN ('user', 'admin')");
            });
            entity.HasKey(entitlement => entitlement.Id);
            entity.Property(entitlement => entitlement.Role).IsRequired().HasMaxLength(16);
            entity.HasOne(entitlement => entitlement.Product)
                .WithMany(product => product.Entitlements)
                .HasForeignKey(entitlement => entitlement.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(entitlement => new { entitlement.UserId, entitlement.ProductId })
                .IsUnique()
                .HasFilter("\"RevokedAt\" IS NULL");
        });

        modelBuilder.Entity<AuditEntry>(entity =>
        {
            entity.ToTable("AuditLog");
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Action).IsRequired().HasMaxLength(64);
            entity.Property(entry => entry.ProductCode).HasMaxLength(64);
            entity.Property(entry => entry.PreviousState).HasMaxLength(64);
            entity.Property(entry => entry.NewState).HasMaxLength(64);
            entity.Property(entry => entry.Reason).HasMaxLength(500);
            entity.Property(entry => entry.Detail).HasMaxLength(500);
            entity.HasIndex(entry => entry.OccurredAt);
        });
    }
}
