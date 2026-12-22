using System.Net;
using System.Security.Claims;
using Gateway.Auth;
using Gateway.Entitlements;
using Gateway.Observability;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Gateway.Endpoints;

public static class BffEndpoints
{
    public static void MapBff(this WebApplication app)
    {
        var bff = app.MapGroup("/bff");

        bff.MapGet("/login", (string? returnUrl) =>
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = LocalReturnUrl.Normalize(returnUrl)
            };
            return Results.Challenge(properties, [AuthSchemes.UserOidc]);
        }).AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);

        bff.MapGet("/signed-in", (string? returnUrl) =>
        {
            var target = WebUtility.HtmlEncode(LocalReturnUrl.Normalize(returnUrl));
            var html = $$"""
                <!doctype html>
                <html lang="en">
                <head>
                  <meta charset="utf-8">
                  <title>Signed in</title>
                </head>
                <body>
                  <p><a id="continue" href="{{target}}">Continue</a></p>
                  <script>
                    setTimeout(function () {
                      window.location.assign(document.getElementById("continue").href);
                    }, 400);
                  </script>
                </body>
                </html>
                """;
            return Results.Content(html, "text/html");
        }).AllowAnonymous();

        bff.MapGet("/me", async (
            ClaimsPrincipal user,
            GatewayDbContext database,
            IIdentityDirectory directory,
            IOptions<PlatformAdminOptions> options,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var entitlements = Array.Empty<string>();
            var platformAdmin = PlatformAdminHandler.HasRoleClaim(user, options.Value.Role);
            if (Guid.TryParse(user.FindFirst("sub")?.Value, out var userId))
            {
                entitlements = await database.UserProductEntitlements
                    .Where(entitlement => entitlement.UserId == userId
                        && entitlement.RevokedAt == null
                        && entitlement.Product.IsActive)
                    .Select(entitlement => entitlement.Product.Code)
                    .Distinct()
                    .ToArrayAsync(cancellationToken);
                if (!platformAdmin)
                {
                    try
                    {
                        platformAdmin = await directory.IsPlatformAdminAsync(userId, cancellationToken);
                    }
                    catch (Exception exception)
                    {
                        loggerFactory.CreateLogger("Gateway.Bff").LogWarning(
                            exception,
                            "Platform admin lookup failed for user {UserId}",
                            userId);
                    }
                }
            }

            return Results.Ok(new BffMeResponse(
                user.FindFirst("sub")?.Value,
                user.FindFirst("preferred_username")?.Value,
                user.FindFirst("name")?.Value,
                user.FindFirst("email")?.Value,
                entitlements,
                platformAdmin));
        }).RequireAuthorization("RequireAuth");

        bff.MapPost("/logout", async (HttpContext context) =>
        {
            var properties = new AuthenticationProperties { RedirectUri = "/" };
            await context.SignOutAsync(AuthSchemes.UserOidc, properties);
            await context.SignOutAsync(AuthSchemes.UserCookie);
            await context.SignOutAsync(AuthSchemes.AdminCookie);

            // A browser navigation cannot set X-CSRF, so the shell asks for JSON and then
            // navigates to the same end-session URL the 302 would have used.
            var accept = context.Request.Headers.Accept.ToString();
            if (context.Response.HasStarted
                || !accept.Contains("application/json", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var location = context.Response.Headers.Location.ToString();
            context.Response.Headers.Remove("Location");
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new { redirectUrl = location });
        }).RequireAuthorization("RequireAuth").RequireRateLimiting(RateLimitPolicies.Logout);
    }
}
