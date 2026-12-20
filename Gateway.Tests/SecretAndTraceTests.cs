using System.Diagnostics;
using System.Security.Claims;
using Gateway.Auth;
using Gateway.Middlewares;
using Microsoft.AspNetCore.Http;
using Gateway.Observability;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Gateway.Tests;

public class SecretAndTraceTests
{
    [Fact]
    public void Refresh_token_property_is_redacted()
    {
        LogEvent? captured = null;
        var logger = new LoggerConfiguration()
            .Enrich.With(new SecretRedactingEnricher())
            .WriteTo.Sink(new DelegateSink(logEvent => captured = logEvent))
            .CreateLogger();

        logger.Information("issued {refresh_token}", "secret-value");

        Assert.NotNull(captured);
        var value = captured.Properties["refresh_token"].ToString();
        Assert.Equal("\"[redacted]\"", value);
        Assert.DoesNotContain("secret-value", captured.RenderMessage());
    }

    [Fact]
    public void Boolean_presence_flags_stay_visible()
    {
        LogEvent? captured = null;
        var logger = new LoggerConfiguration()
            .Enrich.With(new SecretRedactingEnricher())
            .WriteTo.Sink(new DelegateSink(logEvent => captured = logEvent))
            .CreateLogger();

        logger.Information("refreshTokenPresent={RefreshTokenPresent}", true);

        Assert.NotNull(captured);
        Assert.Equal("True", captured.Properties["RefreshTokenPresent"].ToString());
    }

    [Fact]
    public void Session_subject_comes_from_the_oidc_or_cookie_identity()
    {
        var oidc = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", "oidc-user")],
            AuthSchemes.UserOidc));
        var cookie = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", "cookie-admin")],
            AuthSchemes.AdminCookie));

        Assert.Equal("oidc-user", RequestLogMiddleware.Subject(oidc, AuthSchemes.UserCookie, AuthSchemes.UserOidc));
        Assert.Null(RequestLogMiddleware.Subject(oidc, AuthSchemes.AdminCookie, AuthSchemes.AdminOidc));
        Assert.Equal("cookie-admin", RequestLogMiddleware.Subject(cookie, AuthSchemes.AdminCookie, AuthSchemes.AdminOidc));
    }

    [Fact]
    public void Proxy_request_receives_traceparent_and_correlation_id()
    {
        using var source = new ActivitySource("Gateway.Tests");
        using var listener = new ActivityListener
        {
            ShouldListenTo = activitySource => activitySource.Name == "Gateway.Tests",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);
        using var activity = source.StartActivity("proxy");
        Assert.NotNull(activity);

        var context = new DefaultHttpContext();
        context.Items[CorrelationIdMiddleware.ItemKey] = "phase5-corr";
        var request = new HttpRequestMessage(HttpMethod.Get, "https://localhost:7105/api/Expense/GetPaymentMethods");
        request.Headers.TryAddWithoutValidation("Cookie", "session=secret");

        TracePropagation.Apply(request, context);

        Assert.Equal("phase5-corr", request.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());
        Assert.Equal(activity.Id, request.Headers.GetValues(TracePropagation.TraceParent).Single());
        Assert.True(request.Headers.Contains("Cookie"));
    }

    [Fact]
    public void Deployed_settings_do_not_contain_secrets()
    {
        var root = FindRepoRoot();
        var files = new[]
        {
            Path.Combine(root, "Gateway", "appsettings.Staging.json"),
            Path.Combine(root, "Gateway", "appsettings.Production.json"),
            Path.Combine(root, "RupeeWise.Server", "appsettings.Staging.json"),
            Path.Combine(root, "RupeeWise.Server", "appsettings.Production.json")
        };

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("Password=", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"ClientSecret\": \"", text.Replace("\"ClientSecret\": \"\"", ""));
            Assert.Contains("\"DefaultConnection\": \"\"", text);
        }

        var server = File.ReadAllText(Path.Combine(root, "RupeeWise.Server", "appsettings.json"));
        Assert.Contains("\"PermitLimit\": 120", server);
        var lifetime = File.ReadAllText(Path.Combine(root, "Gateway", "realm-export.json"));
        Assert.Contains("\"accessTokenLifespan\": 300", lifetime);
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

    private sealed class DelegateSink : ILogEventSink
    {
        private readonly Action<LogEvent> _write;

        public DelegateSink(Action<LogEvent> write)
        {
            _write = write;
        }

        public void Emit(LogEvent logEvent)
        {
            _write(logEvent);
        }
    }
}
