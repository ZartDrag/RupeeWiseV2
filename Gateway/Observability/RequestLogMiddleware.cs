using System.Diagnostics;
using System.Security.Claims;
using Gateway.Auth;
using Serilog.Context;

namespace Gateway.Observability;

public sealed class RequestLogMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLogMiddleware> _logger;

    public RequestLogMiddleware(RequestDelegate next, ILogger<RequestLogMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Cookie sign-in keeps the OIDC identity type (User.Oidc / Admin.Oidc).
        // The testing sign-in uses the cookie scheme name. Both are the same session.
        var userSub = Subject(context.User, AuthSchemes.UserCookie, AuthSchemes.UserOidc);
        var adminSub = Subject(context.User, AuthSchemes.AdminCookie, AuthSchemes.AdminOidc);
        using (userSub is null ? null : LogContext.PushProperty("UserId", userSub))
        using (adminSub is null ? null : LogContext.PushProperty("AdminId", adminSub))
        {
            var start = Stopwatch.GetTimestamp();
            await _next(context);
            if (IsQuiet(context.Request.Path))
            {
                return;
            }

            var elapsed = (int)Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            _logger.LogInformation(
                "Request {Method} {Path} completed {StatusCode} in {ElapsedMs} ms",
                context.Request.Method,
                context.Request.Path.Value,
                context.Response.StatusCode,
                elapsed);
        }
    }

    public static bool IsQuiet(PathString path)
    {
        return path.StartsWithSegments("/health")
            || path.StartsWithSegments("/ready")
            || path.StartsWithSegments("/metrics");
    }

    public static string? Subject(ClaimsPrincipal principal, params string[] authenticationTypes)
    {
        var identity = principal.Identities.FirstOrDefault(candidate =>
            candidate.IsAuthenticated
            && authenticationTypes.Any(type => string.Equals(candidate.AuthenticationType, type, StringComparison.Ordinal)));
        var subject = identity?.FindFirst("sub")?.Value;
        return string.IsNullOrEmpty(subject) ? null : subject;
    }
}
