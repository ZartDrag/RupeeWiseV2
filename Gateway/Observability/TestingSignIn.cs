using System.Security.Claims;
using System.Text;
using Gateway.Auth;
using Microsoft.AspNetCore.Authentication;

namespace Gateway.Observability;

public static class TestingSignIn
{
    public static void Map(WebApplication app)
    {
        if (!app.Environment.IsEnvironment("Testing"))
        {
            return;
        }

        app.MapPost("/test/admin-sign-in", async (HttpContext context, TestSignIn body) =>
        {
            var subject = string.IsNullOrWhiteSpace(body.Sub) ? "00000000-0000-0000-0000-0000000000a1" : body.Sub;
            var identity = new ClaimsIdentity(
                [
                    new Claim("sub", subject),
                    new Claim("roles", "platform-admin"),
                    new Claim(ClaimTypes.Role, "platform-admin")
                ],
                AuthSchemes.AdminCookie);
            await context.SignInAsync(AuthSchemes.AdminCookie, new ClaimsPrincipal(identity));
            return Results.NoContent();
        }).AllowAnonymous();

        app.MapPost("/test/user-sign-in", async (HttpContext context, TestSignIn body) =>
        {
            var subject = string.IsNullOrWhiteSpace(body.Sub) ? "00000000-0000-0000-0000-0000000000b1" : body.Sub;
            var identity = new ClaimsIdentity([new Claim("sub", subject)], AuthSchemes.UserCookie);
            var properties = new AuthenticationProperties();
            if (!string.IsNullOrEmpty(body.AccessToken))
            {
                var expires = DateTimeOffset.UtcNow.AddMinutes(5).ToString("o");
                properties.StoreTokens(
                [
                    new AuthenticationToken { Name = "access_token", Value = body.AccessToken },
                    new AuthenticationToken { Name = "access_token||" + AuthSchemes.UserOidc, Value = body.AccessToken },
                    new AuthenticationToken { Name = "expires_at", Value = expires },
                    new AuthenticationToken { Name = "expires_at||" + AuthSchemes.UserOidc, Value = expires }
                ]);
            }

            await context.SignInAsync(AuthSchemes.UserCookie, new ClaimsPrincipal(identity), properties);
            return Results.NoContent();
        }).AllowAnonymous();
    }

    public static string UnsignedJwt(string payloadJson)
    {
        return Base64Url("{\"alg\":\"none\"}") + "." + Base64Url(payloadJson) + ".";
    }

    private static string Base64Url(string value)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public sealed class TestSignIn
    {
        public string? Sub { get; set; }

        public string? AccessToken { get; set; }
    }
}
