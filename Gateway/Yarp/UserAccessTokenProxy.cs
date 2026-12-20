using Duende.AccessTokenManagement.OpenIdConnect;
using Gateway.Auth;
using Yarp.ReverseProxy;
using Yarp.ReverseProxy.Model;

namespace Gateway.Yarp;

public static class UserAccessTokenProxy
{
    public static void UseUserAccessToken(this IReverseProxyApplicationBuilder pipeline)
    {
        pipeline.Use(async (context, next) =>
        {
            var feature = context.Features.Get<IReverseProxyFeature>();
            var policy = feature?.Route.Config.AuthorizationPolicy;
            if (!UserAccessTokenTransformProvider.ForwardsUserAccessToken(policy))
            {
                await next();
                return;
            }

            if (context.Items.TryGetValue(UserAccessTokenTransformProvider.ItemKey, out var ready)
                && ready is string existing
                && existing.Length > 0)
            {
                await next();
                return;
            }

            // Duende 4.3 UserTokenRequestConcurrencyControl already serializes refresh
            // for one session. A second lock here would only queue the same work.
            var result = await context.GetUserAccessTokenAsync(
                new UserTokenRequestParameters
                {
                    ChallengeScheme = Duende.AccessTokenManagement.Scheme.Parse(AuthSchemes.UserOidc)
                },
                context.RequestAborted);
            if (!result.Succeeded || result.Token is null)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            var accessToken = result.Token.AccessToken.ToString();
            if (string.IsNullOrEmpty(accessToken))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            context.Items[UserAccessTokenTransformProvider.ItemKey] = accessToken;
            await next();
        });
    }
}
