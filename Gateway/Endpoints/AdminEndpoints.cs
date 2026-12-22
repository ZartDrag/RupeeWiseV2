using System.Net;
using System.Security.Claims;
using Duende.AccessTokenManagement.OpenIdConnect;
using Gateway.Auth;
using Gateway.Entitlements;
using Gateway.Observability;
using Gateway.Yarp;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
using Serilog.Context;
using Yarp.ReverseProxy.Forwarder;

namespace Gateway.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdmin(this WebApplication app)
    {
        app.MapGet("/admin/login", (string? returnUrl, HttpContext context) =>
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = LocalReturnUrl.NormalizeAdmin(returnUrl)
            };
            return Results.Challenge(properties, [AuthSchemes.AdminOidc]);
        }).AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);

        app.MapGet("/admin/signed-in", (string? returnUrl) =>
        {
            var target = WebUtility.HtmlEncode(LocalReturnUrl.NormalizeAdmin(returnUrl));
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

        if (app.Environment.IsDevelopment())
        {
            app.MapGet("/admin", async (HttpContext context, IHttpForwarder forwarder, ShellDevForwarderClient client) =>
            {
                context.Request.Path = "/admin.html";
                await forwarder.SendAsync(
                    context,
                    ShellDevForwarderClient.Destination,
                    client.Invoker,
                    new ForwarderRequestConfig(),
                    new ShellDevTransformer());
            }).RequireAuthorization("RequirePlatformAdmin").RequireRateLimiting(RateLimitPolicies.Admin);
        }
        else
        {
            app.MapGet("/admin", (IWebHostEnvironment environment) =>
            {
                var path = Path.Combine(ShellDevProxy.ShellDist(environment), "admin.html");
                if (!File.Exists(path))
                {
                    return Results.Text("Admin build was not found.", statusCode: StatusCodes.Status404NotFound);
                }

                return Results.File(path, "text/html");
            }).RequireAuthorization("RequirePlatformAdmin").RequireRateLimiting(RateLimitPolicies.Admin);
        }

        var admin = app.MapGroup("/api/admin")
            .RequireAuthorization("RequirePlatformAdmin")
            .RequireRateLimiting(RateLimitPolicies.Admin);
        admin.AddEndpointFilter(async (context, next) =>
        {
            try
            {
                var sub = context.HttpContext.User.FindFirst("sub")?.Value ?? "unknown";
                using (LogContext.PushProperty("AdminId", sub))
                {
                    return await next(context);
                }
            }
            catch (AdminOperationException exception)
            {
                return Results.Problem(title: exception.Message, statusCode: exception.StatusCode);
            }
        });

        admin.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new
        {
            userId = user.FindFirst("sub")?.Value,
            username = user.FindFirst("preferred_username")?.Value,
            name = user.FindFirst("name")?.Value
        }));

        admin.MapGet("/users", async (string? search, IIdentityDirectory directory, CancellationToken cancellationToken) =>
        {
            var users = await directory.SearchUsersAsync(search, cancellationToken);
            return Results.Ok(users);
        });

        admin.MapPost("/users", async (CreateUserBody body, ClaimsPrincipal user, IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            var created = await entitlements.CreateUserAsync(
                Actor(user),
                new NewDirectoryUser(body.Username, body.Email, body.FirstName, body.LastName, body.Password),
                body.Reason,
                cancellationToken);
            return Results.Ok(created);
        });

        admin.MapPost("/users/{id:guid}/enabled", async (Guid id, EnabledBody body, ClaimsPrincipal user, IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            await entitlements.SetUserEnabledAsync(Actor(user), id, body.Enabled, body.Reason, cancellationToken);
            return Results.Ok();
        });

        admin.MapPost("/users/{id:guid}/platform-admin", async (Guid id, EnabledBody body, ClaimsPrincipal user, IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            await entitlements.SetPlatformAdminAsync(Actor(user), id, body.Enabled, body.Reason, cancellationToken);
            return Results.Ok();
        });

        admin.MapGet("/users/{id:guid}/entitlements", async (Guid id, IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            return Results.Ok(await entitlements.ListEntitlementsAsync(id, cancellationToken));
        });

        admin.MapGet("/products", async (IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            return Results.Ok(await entitlements.ListProductsAsync(cancellationToken));
        });

        admin.MapPost("/products", async (CreateProductBody body, ClaimsPrincipal user, IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            var product = await entitlements.CreateProductAsync(Actor(user), body.Code, body.Name, body.Reason, cancellationToken);
            return Results.Ok(product);
        });

        admin.MapPost("/products/{code}/enabled", async (string code, EnabledBody body, ClaimsPrincipal user, IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            await entitlements.SetProductEnabledAsync(Actor(user), code, body.Enabled, body.Reason, cancellationToken);
            return Results.Ok();
        });

        admin.MapPost("/entitlements/grant", async (GrantBody body, ClaimsPrincipal user, IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            await entitlements.GrantAsync(Actor(user), body.UserId, body.ProductCode, body.Role, body.Reason, cancellationToken);
            return Results.Ok();
        });

        admin.MapPost("/entitlements/revoke", async (RevokeBody body, ClaimsPrincipal user, IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            await entitlements.RevokeAsync(Actor(user), body.UserId, body.ProductCode, body.Reason, cancellationToken);
            return Results.Ok();
        });

        admin.MapGet("/audit", async (string? search, int? take, IEntitlementService entitlements, CancellationToken cancellationToken) =>
        {
            return Results.Ok(await entitlements.SearchAuditAsync(search, take ?? 100, cancellationToken));
        });

        admin.MapPost("/logout", async (HttpContext context, IConfiguration configuration, ILoggerFactory loggerFactory) =>
        {
            var parameters = new UserTokenRequestParameters
            {
                ChallengeScheme = Duende.AccessTokenManagement.Scheme.Parse(AuthSchemes.AdminOidc)
            };
            try
            {
                await context.RevokeRefreshTokenAsync(parameters);
            }
            catch (Exception exception)
            {
                loggerFactory.CreateLogger("Gateway.Admin").LogWarning(exception, "Admin refresh token revocation failed");
            }

            var idToken = await context.GetTokenAsync(AuthSchemes.AdminCookie, "id_token");
            await context.SignOutAsync(AuthSchemes.AdminCookie);
            var authority = configuration["Authentication:AdminOpenIdConnect:Authority"]?.TrimEnd('/');
            var clientId = configuration["Authentication:AdminOpenIdConnect:ClientId"] ?? "gateway-admin";
            var returnUrl = $"{context.Request.Scheme}://{context.Request.Host}/admin/login";
            var redirectUrl = authority
                + "/protocol/openid-connect/logout?client_id="
                + Uri.EscapeDataString(clientId)
                + "&post_logout_redirect_uri="
                + Uri.EscapeDataString(returnUrl);
            if (!string.IsNullOrEmpty(idToken))
            {
                redirectUrl += "&id_token_hint=" + Uri.EscapeDataString(idToken);
            }

            return Results.Ok(new { redirectUrl });
        }).RequireRateLimiting(RateLimitPolicies.Logout);
    }

    private static Guid Actor(ClaimsPrincipal user)
    {
        var subject = user.FindFirst("sub")?.Value;
        if (!Guid.TryParse(subject, out var actor))
        {
            throw new AdminOperationException(StatusCodes.Status401Unauthorized, "The admin session has no user id.");
        }

        return actor;
    }

    private sealed record CreateUserBody(string Username, string? Email, string? FirstName, string? LastName, string Password, string? Reason);
    private sealed record EnabledBody(bool Enabled, string? Reason);
    private sealed record CreateProductBody(string Code, string Name, string? Reason);
    private sealed record GrantBody(Guid UserId, string ProductCode, string Role, string? Reason);
    private sealed record RevokeBody(Guid UserId, string ProductCode, string? Reason);
}
