using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Gateway.Observability;

public static class RateLimitPolicies
{
    public const string Auth = "Auth";
    public const string Logout = "Logout";
    public const string Admin = "Admin";
    public const string ProductWrites = "ProductWrites";
}

public sealed class RateLimitSettings
{
    public const string SectionName = "RateLimiting";

    public bool TrustForwardedHeaders { get; set; }

    public WindowLimit Auth { get; set; } = new() { PermitLimit = 10, WindowSeconds = 60 };

    public WindowLimit Logout { get; set; } = new() { PermitLimit = 30, WindowSeconds = 60 };

    public WindowLimit Admin { get; set; } = new() { PermitLimit = 60, WindowSeconds = 60 };

    public WindowLimit ProductWrites { get; set; } = new() { PermitLimit = 120, WindowSeconds = 60 };
}

public sealed class WindowLimit
{
    public int PermitLimit { get; set; } = 100;

    public int WindowSeconds { get; set; } = 60;
}

public static class RateLimitingExtensions
{
    public static IServiceCollection AddGatewayRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        return services.AddWindowRateLimiting(configuration, includeAdmin: true);
    }

    public static IServiceCollection AddProductWriteRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        return services.AddWindowRateLimiting(configuration, includeAdmin: false);
    }

    private static IServiceCollection AddWindowRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration,
        bool includeAdmin)
    {
        var settings = configuration.GetSection(RateLimitSettings.SectionName).Get<RateLimitSettings>() ?? new RateLimitSettings();
        services.AddSingleton(settings);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = Reject;
            if (includeAdmin)
            {
                options.AddPolicy(RateLimitPolicies.Auth, http => Fixed(ClientAddress(http), settings.Auth));
                options.AddPolicy(RateLimitPolicies.Logout, http => Fixed(Caller(http), settings.Logout));
                options.AddPolicy(RateLimitPolicies.Admin, http => Fixed(Caller(http), settings.Admin));
            }

            options.AddPolicy(RateLimitPolicies.ProductWrites, http =>
            {
                if (!IsWrite(http.Request.Method))
                {
                    return RateLimitPartition.GetNoLimiter("read");
                }

                return Fixed(Caller(http), settings.ProductWrites);
            });
        });
        return services;
    }

    private static ValueTask Reject(OnRejectedContext context, CancellationToken cancellationToken)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            context.HttpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        context.HttpContext.Response.ContentType = "application/json";
        return new ValueTask(context.HttpContext.Response.WriteAsync(
            "{\"error\":\"Too many requests.\",\"status\":429}",
            cancellationToken));
    }

    private static RateLimitPartition<string> Fixed(string key, WindowLimit limit)
    {
        var permits = Math.Max(1, limit.PermitLimit);
        var window = TimeSpan.FromSeconds(Math.Max(1, limit.WindowSeconds));
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0
        });
    }

    public static string Caller(HttpContext context)
    {
        var subject = context.User.FindFirst("sub")?.Value;
        if (!string.IsNullOrEmpty(subject))
        {
            return "user:" + subject;
        }

        return ClientAddress(context);
    }

    public static string ClientAddress(HttpContext context)
    {
        return "ip:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown");
    }

    public static bool IsWrite(string method)
    {
        return HttpMethods.IsPost(method)
            || HttpMethods.IsPut(method)
            || HttpMethods.IsPatch(method)
            || HttpMethods.IsDelete(method);
    }
}
