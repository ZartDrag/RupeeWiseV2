using Microsoft.AspNetCore.Authentication;

namespace Gateway.Auth;

// Authorization reads __Host-rw.admin, but the rate limiter runs first and the
// default scheme is the user cookie. Without this, every admin on one address
// shares a single bucket.
public sealed class AdminPrincipalMiddleware
{
    private readonly RequestDelegate _next;

    public AdminPrincipalMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/admin") || path.StartsWithSegments("/api/admin"))
        {
            var result = await context.AuthenticateAsync(AuthSchemes.AdminCookie);
            if (result.Succeeded && result.Principal is not null)
            {
                context.User = result.Principal;
            }
        }

        await _next(context);
    }
}
