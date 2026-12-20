using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;

namespace RupeeWise.Server.Tests.Support
{
    public sealed class RupeeWiseApiFactory : WebApplicationFactory<Program>
    {
        public RupeeWiseApiFactory()
        {
            using var scope = Services.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<RupeeWiseDbContext>();
            database.Database.Migrate();
        }

        public HttpClient CreateClientFor(Guid userId)
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, userId.ToString());
            return client;
        }

        public async Task DeleteTestUsersAsync()
        {
            using var scope = Services.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<RupeeWiseDbContext>();
            var userA = TestUsers.A;
            var userB = TestUsers.B;
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"""DELETE FROM "ExpenseMasters" WHERE "UserId" = {userA} OR "UserId" = {userB}""");
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"""DELETE FROM "CardMasters" WHERE "Id" IN (SELECT "Id" FROM "PaymentMasters" WHERE "UserId" = {userA} OR "UserId" = {userB})""");
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"""DELETE FROM "BankMasters" WHERE "Id" IN (SELECT "Id" FROM "PaymentMasters" WHERE "UserId" = {userA} OR "UserId" = {userB})""");
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"""DELETE FROM "CashMasters" WHERE "Id" IN (SELECT "Id" FROM "PaymentMasters" WHERE "UserId" = {userA} OR "UserId" = {userB})""");
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"""DELETE FROM "PaymentMasters" WHERE "UserId" = {userA} OR "UserId" = {userB}""");
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"""DELETE FROM "ExpenseGroupMasters" WHERE "UserId" = {userA} OR "UserId" = {userB}""");
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"""DELETE FROM "UserOnboarding" WHERE "UserId" = {userA} OR "UserId" = {userB}""");
        }

        public static void SetUser(IServiceProvider services, Guid userId)
        {
            var accessor = services.GetRequiredService<IHttpContextAccessor>();
            var identity = new ClaimsIdentity(new[] { new Claim("sub", userId.ToString()) }, TestAuthHandler.SchemeName);
            accessor.HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication()
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                });

                services.PostConfigure<AuthorizationOptions>(options =>
                {
                    options.DefaultPolicy = new AuthorizationPolicyBuilder(TestAuthHandler.SchemeName)
                        .RequireAuthenticatedUser()
                        .Build();
                });
            });
        }
    }

    public sealed class JwtPipelineFactory : WebApplicationFactory<Program>
    {
        public JwtPipelineFactory()
        {
            using var scope = Services.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<RupeeWiseDbContext>();
            database.Database.Migrate();
        }
    }
}
