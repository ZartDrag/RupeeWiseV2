using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Gateway;
using Gateway.Auth;
using Gateway.Observability;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Gateway.Tests;

public class GatewayPipelineTests : IClassFixture<GatewayPipelineFactory>
{
    private readonly GatewayPipelineFactory _factory;

    public GatewayPipelineTests(GatewayPipelineFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_is_alive_and_echoes_a_safe_correlation_id()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.TryAddWithoutValidation("X-Correlation-ID", "phase5-health");
        var echoed = await client.SendAsync(request);
        Assert.Equal("phase5-health", echoed.Headers.GetValues("X-Correlation-ID").Single());

        using var rejected = new HttpRequestMessage(HttpMethod.Get, "/health");
        rejected.Headers.TryAddWithoutValidation("X-Correlation-ID", "***");
        var replaced = await client.SendAsync(rejected);
        var generated = replaced.Headers.GetValues("X-Correlation-ID").Single();
        Assert.DoesNotContain("*", generated);
        Assert.Equal(32, generated.Length);
    }

    [Fact]
    public async Task Completion_log_keeps_the_correlation_id_and_drops_the_query()
    {
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/bff/me?code=secret-code");
        request.Headers.TryAddWithoutValidation("X-Correlation-ID", "phase5-log");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var completed = _factory.Logs.Events.Last(log =>
            log.Properties.TryGetValue("CorrelationId", out var id) && id.ToString().Contains("phase5-log"));
        var rendered = completed.RenderMessage();
        Assert.Contains("/bff/me", rendered);
        Assert.DoesNotContain("secret-code", rendered);
        Assert.DoesNotContain("secret-code", completed.Properties.Values.Select(value => value.ToString()));
    }

    [Fact]
    public void Session_cookies_are_host_only()
    {
        using var scope = _factory.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>();
        foreach (var scheme in new[] { AuthSchemes.UserCookie, AuthSchemes.AdminCookie })
        {
            var cookie = options.Get(scheme).Cookie;
            Assert.True(cookie.HttpOnly);
            Assert.Equal(CookieSecurePolicy.Always, cookie.SecurePolicy);
            Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
            Assert.Equal("/", cookie.Path);
        }

        Assert.Equal("__Host-rw.session", options.Get(AuthSchemes.UserCookie).Cookie.Name);
        Assert.Equal("__Host-rw.admin", options.Get(AuthSchemes.AdminCookie).Cookie.Name);
    }

    [Fact]
    public async Task Logout_without_csrf_is_forbidden()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsync("/bff/logout", new StringContent(""));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Signed_in_user_without_entitlement_is_forbidden_before_the_proxy()
    {
        var client = _factory.CreateClient();
        var token = TestingSignIn.UnsignedJwt("{\"sub\":\"00000000-0000-0000-0000-0000000000b1\"}");
        var signIn = await client.PostAsJsonAsync("/test/user-sign-in", new { sub = "00000000-0000-0000-0000-0000000000b1", accessToken = token });
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);

        var response = await client.GetAsync("/api/rupeewise/Expense/GetPaymentMethods");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("access_token", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Metrics_endpoint_is_available_when_enabled()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/metrics");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("rupeewise_sessions_active", body);
    }
}

public class GatewayRateLimitTests : IClassFixture<GatewayRateLimitFactory>
{
    private readonly GatewayRateLimitFactory _factory;

    public GatewayRateLimitTests(GatewayRateLimitFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Eleventh_login_is_rejected()
    {
        var client = _factory.CreateClient();
        HttpResponseMessage? last = null;
        for (var attempt = 0; attempt < 11; attempt++)
        {
            last = await client.GetAsync("/bff/login");
        }

        Assert.NotNull(last);
        Assert.Equal(HttpStatusCode.TooManyRequests, last.StatusCode);
        Assert.True(last.Headers.Contains("Retry-After"));
        var body = await last.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(429, body.GetProperty("status").GetInt32());
        Assert.Equal("Too many requests.", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Admin_calls_are_limited_per_admin()
    {
        var first = _factory.CreateClient();
        var second = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.NoContent, (await first.PostAsJsonAsync("/test/admin-sign-in", new { sub = "00000000-0000-0000-0000-0000000000a1" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await second.PostAsJsonAsync("/test/admin-sign-in", new { sub = "00000000-0000-0000-0000-0000000000a2" })).StatusCode);

        HttpStatusCode firstStatus = HttpStatusCode.OK;
        for (var attempt = 0; attempt < 61; attempt++)
        {
            firstStatus = (await first.GetAsync("/api/admin/me")).StatusCode;
        }

        var secondStatus = (await second.GetAsync("/api/admin/me")).StatusCode;
        Assert.Equal(HttpStatusCode.TooManyRequests, firstStatus);
        Assert.Equal(HttpStatusCode.OK, secondStatus);
    }

    [Fact]
    public async Task Product_writes_are_limited_and_reads_are_not()
    {
        var client = _factory.CreateClient();
        HttpStatusCode writeStatus = HttpStatusCode.OK;
        for (var attempt = 0; attempt < 121; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/rupeewise/Bank/AddUpdateBankInfo");
            request.Headers.TryAddWithoutValidation("X-CSRF", "1");
            request.Content = new StringContent("{}");
            writeStatus = (await client.SendAsync(request)).StatusCode;
        }

        var read = await client.GetAsync("/api/rupeewise/Expense/GetPaymentMethods");
        Assert.Equal(HttpStatusCode.TooManyRequests, writeStatus);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, read.StatusCode);
    }
}

public class GatewayProductionTests
{
    [Fact]
    public async Task Production_starts_without_metrics()
    {
        await using var factory = new WebApplicationFactory<GatewayApp>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
        });
        factory.ClientOptions.BaseAddress = new Uri("https://localhost");
        var client = factory.CreateClient();
        var health = await client.GetAsync("/health");
        var metrics = await client.GetAsync("/metrics");
        var ready = await client.GetAsync("/ready");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, metrics.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }
}

public class GatewayPipelineFactory : WebApplicationFactory<GatewayApp>
{
    public InMemoryLogSink Logs { get; } = new();

    public GatewayPipelineFactory()
    {
        ClientOptions.BaseAddress = new Uri("https://localhost");
        InMemoryLogSink.Capture = Logs;
        using var scope = Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<GatewayDbContext>();
        database.Database.Migrate();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Observability:Prometheus:Enabled", "true");
        builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");
        builder.UseSetting("RateLimiting:Admin:PermitLimit", "1000");
        builder.UseSetting("RateLimiting:ProductWrites:PermitLimit", "1000");
        builder.ConfigureServices(services => services.AddSingleton(Logs));
    }
}

public class GatewayRateLimitFactory : WebApplicationFactory<GatewayApp>
{
    public GatewayRateLimitFactory()
    {
        ClientOptions.BaseAddress = new Uri("https://localhost");
        ClientOptions.AllowAutoRedirect = false;
        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<GatewayDbContext>().Database.Migrate();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Observability:Prometheus:Enabled", "false");
        builder.ConfigureServices(services =>
        {
            services.PostConfigure<OpenIdConnectOptions>(AuthSchemes.UserOidc, StubOidcChallenge);
            services.PostConfigure<OpenIdConnectOptions>(AuthSchemes.AdminOidc, StubOidcChallenge);
        });
    }

    private static void StubOidcChallenge(OpenIdConnectOptions options)
    {
        var configuration = new OpenIdConnectConfiguration
        {
            Issuer = "http://keycloak.test/realms/Realm1",
            AuthorizationEndpoint = "https://keycloak.test/authorize"
        };
        options.Configuration = configuration;
        options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
        options.RequireHttpsMetadata = false;
        options.Events.OnRedirectToIdentityProvider = context =>
        {
            context.HandleResponse();
            context.Response.StatusCode = StatusCodes.Status302Found;
            return Task.CompletedTask;
        };
    }
}
