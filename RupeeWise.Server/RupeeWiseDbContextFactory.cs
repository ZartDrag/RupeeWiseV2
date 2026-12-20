using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using RupeeWise.Server.Auth;

namespace RupeeWise.Server
{
    public sealed class RupeeWiseDbContextFactory : IDesignTimeDbContextFactory<RupeeWiseDbContext>
    {
        public RupeeWiseDbContext CreateDbContext(string[] args)
        {
            var basePath = Directory.GetCurrentDirectory();
            if (!File.Exists(Path.Combine(basePath, "appsettings.json")))
            {
                basePath = AppContext.BaseDirectory;
            }

            var configuration = new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .Build();

            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string DefaultConnection is required.");

            var options = new DbContextOptionsBuilder<RupeeWiseDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            return new RupeeWiseDbContext(options, new DesignTimeCurrentUser());
        }

        private sealed class DesignTimeCurrentUser : ICurrentUserService
        {
            public Guid UserId => Guid.Empty;
        }
    }
}
