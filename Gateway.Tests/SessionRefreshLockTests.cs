using System.Net;
using System.Security.Claims;
using System.Text;
using Gateway.Auth;
using Gateway.Entitlements;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Gateway.Tests;

public class SessionRefreshLockTests
{
    [Fact]
    public async Task Overlapping_refreshes_for_one_user_use_one_token_request()
    {
        var userId = Guid.NewGuid();
        var handler = new HoldingHandler();
        await using var first = CreateRefresher(userId, handler, out var firstTransaction);
        await using var second = CreateRefresher(userId, handler, out var secondTransaction);
        await using (firstTransaction)
        await using (secondTransaction)
        {
            var left = first.Refresher.RefreshUserAsync(userId, CancellationToken.None);
            Assert.True(await Awaited(handler.First.Task));
            await Task.Delay(200);
            Assert.Equal(1, handler.Calls);

            var right = second.Refresher.RefreshUserAsync(userId, CancellationToken.None);
            await Task.Delay(200);
            Assert.Equal(1, handler.Calls);

            handler.Release.TrySetResult();
            await Task.WhenAll(left, right);
            Assert.Equal(2, handler.Calls);
        }
    }

    [Fact]
    public async Task Different_users_refresh_at_the_same_time()
    {
        var handler = new HoldingHandler(releaseAt: 2);
        await using var first = CreateRefresher(Guid.NewGuid(), handler, out var firstTransaction);
        await using var second = CreateRefresher(Guid.NewGuid(), handler, out var secondTransaction);
        await using (firstTransaction)
        await using (secondTransaction)
        {
            var left = first.Refresher.RefreshUserAsync(first.UserId, CancellationToken.None);
            var right = second.Refresher.RefreshUserAsync(second.UserId, CancellationToken.None);
            Assert.True(await Awaited(handler.BothStarted.Task));
            Assert.Equal(2, handler.Calls);
            handler.Release.TrySetResult();
            await Task.WhenAll(left, right);
        }
    }

    private static RefreshScope CreateRefresher(Guid userId, HttpMessageHandler handler, out Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(FindRepoRoot(), "Gateway", "appsettings.json"))
            .Build();
        var options = new DbContextOptionsBuilder<GatewayDbContext>()
            .UseNpgsql(configuration.GetConnectionString("DefaultConnection"))
            .Options;
        var database = new GatewayDbContext(options);
        transaction = database.Database.BeginTransaction();
        var protection = new EphemeralDataProtectionProvider();
        var protector = protection.CreateProtector(AuthTicketProtection.Purpose);
        var identity = new ClaimsIdentity([new Claim("sub", userId.ToString())], AuthSchemes.UserCookie);
        var properties = new AuthenticationProperties();
        properties.StoreTokens(
        [
            new AuthenticationToken { Name = "refresh_token", Value = "refresh-" + userId.ToString("N") },
            new AuthenticationToken { Name = "access_token", Value = "access-" + userId.ToString("N") }
        ]);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), properties, AuthSchemes.UserCookie);
        database.AuthTickets.Add(new AuthTicket
        {
            Key = "phase5-" + Guid.NewGuid().ToString("N"),
            Scheme = AuthSchemes.UserCookie,
            UserId = userId,
            Value = protector.Protect(TicketSerializer.Default.Serialize(ticket)),
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1)
        });
        database.SaveChanges();

        var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:OpenIdConnect:Authority"] = "http://keycloak.test/realms/Realm1",
            ["Authentication:OpenIdConnect:ClientId"] = "gateway-frontend",
            ["Authentication:OpenIdConnect:ClientSecret"] = "test-secret"
        }).Build();
        var refresher = new SessionTokenRefresher(
            database,
            new StubClientFactory(handler),
            protection,
            settings,
            NullLogger<SessionTokenRefresher>.Instance);
        return new RefreshScope(database, refresher, userId);
    }

    private static async Task<bool> Awaited(Task task)
    {
        var completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(8)));
        return completed == task;
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "RupeeWise.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }

    private sealed class RefreshScope : IAsyncDisposable
    {
        public GatewayDbContext Database { get; }
        public SessionTokenRefresher Refresher { get; }
        public Guid UserId { get; }

        public RefreshScope(GatewayDbContext database, SessionTokenRefresher refresher, Guid userId)
        {
            Database = database;
            Refresher = refresher;
            UserId = userId;
        }

        public async ValueTask DisposeAsync()
        {
            await Database.DisposeAsync();
        }
    }

    private sealed class StubClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public StubClientFactory(HttpMessageHandler handler)
        {
            _handler = handler;
        }

        public HttpClient CreateClient(string name)
        {
            return new HttpClient(_handler, disposeHandler: false);
        }
    }

    private sealed class HoldingHandler : HttpMessageHandler
    {
        private readonly int _releaseAt;
        public int Calls;
        public TaskCompletionSource First { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource BothStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public HoldingHandler(int releaseAt = 0)
        {
            _releaseAt = releaseAt;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var count = Interlocked.Increment(ref Calls);
            if (count == 1)
            {
                First.TrySetResult();
            }

            if (_releaseAt > 0 && count >= _releaseAt)
            {
                BothStarted.TrySetResult();
            }

            await Release.Task.WaitAsync(cancellationToken);
            var json = "{\"access_token\":\"new-access\",\"refresh_token\":\"new-refresh\",\"expires_in\":300}";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }
    }
}
