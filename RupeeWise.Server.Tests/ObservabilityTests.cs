using System.Net;
using System.Net.Http.Json;
using Xunit;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RupeeWise.Server.Tests.Support;

namespace RupeeWise.Server.Tests
{
    [Collection("database")]
    public sealed class ObservabilityTests
    {
        private readonly RupeeWiseApiFactory _factory;

        public ObservabilityTests(RupeeWiseApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Health_and_readiness_respond()
        {
            var client = _factory.CreateClient();
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/ready")).StatusCode);
        }

        [Fact]
        public async Task Correlation_id_is_echoed()
        {
            var client = _factory.CreateClientFor(TestUsers.A);
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/Expense/GetPaymentMethods");
            request.Headers.TryAddWithoutValidation("X-Correlation-ID", "phase5-server");
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("phase5-server", response.Headers.GetValues("X-Correlation-ID").Single());
        }

        [Fact]
        public async Task Parallel_payment_method_reads_succeed()
        {
            var client = _factory.CreateClientFor(TestUsers.A);
            var calls = Enumerable.Range(0, 20)
                .Select(_ => client.GetAsync("/api/Expense/GetPaymentMethods"))
                .ToArray();
            var responses = await Task.WhenAll(calls);
            Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        }
    }

    public sealed class ProductWriteRateLimitTests : IClassFixture<WriteLimitFactory>
    {
        private readonly WriteLimitFactory _factory;

        public ProductWriteRateLimitTests(WriteLimitFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Writes_past_the_configured_limit_do_not_change_state()
        {
            var userId = Guid.NewGuid();
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, userId.ToString());

            var statuses = new List<HttpStatusCode>();
            for (var attempt = 0; attempt < 4; attempt++)
            {
                var response = await client.PostAsJsonAsync("/api/Cash/AddCashInfo", new { amount = 5 });
                statuses.Add(response.StatusCode);
            }

            Assert.Equal(HttpStatusCode.OK, statuses[0]);
            Assert.Equal(HttpStatusCode.OK, statuses[1]);
            Assert.Equal(HttpStatusCode.OK, statuses[2]);
            Assert.Equal(HttpStatusCode.TooManyRequests, statuses[3]);
            Assert.True((await client.GetAsync("/api/Expense/GetPaymentMethods")).IsSuccessStatusCode);

            await using var scope = _factory.Services.CreateAsyncScope();
            RupeeWiseApiFactory.SetUser(scope.ServiceProvider, userId);
            var database = scope.ServiceProvider.GetRequiredService<RupeeWiseDbContext>();
            var count = await database.CashMasters.CountAsync();
            Assert.Equal(3, count);
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"""DELETE FROM "CashMasters" WHERE "Id" IN (SELECT "Id" FROM "PaymentMasters" WHERE "UserId" = {userId})""");
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"""DELETE FROM "PaymentMasters" WHERE "UserId" = {userId}""");
        }
    }

    public sealed class WriteLimitFactory : WebApplicationFactory<Program>
    {
        public WriteLimitFactory()
        {
            using var scope = Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<RupeeWiseDbContext>().Database.Migrate();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("RateLimiting:ProductWrites:PermitLimit", "3");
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
}
