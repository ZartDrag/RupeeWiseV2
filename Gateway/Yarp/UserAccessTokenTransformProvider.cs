using System.Net.Http.Headers;
using Gateway.Middlewares;
using Gateway.Observability;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace Gateway.Yarp;

public sealed class UserAccessTokenTransformProvider : ITransformProvider
{
    public const string ItemKey = "Gateway.UserAccessToken";
    private readonly ILogger<UserAccessTokenTransformProvider> _logger;

    public UserAccessTokenTransformProvider(ILogger<UserAccessTokenTransformProvider> logger)
    {
        _logger = logger;
    }

    public void Apply(TransformBuilderContext context)
    {
        if (!ForwardsUserAccessToken(context.Route.AuthorizationPolicy))
        {
            return;
        }

        _logger.LogInformation("User access token transform applied to route {RouteId}", context.Route.RouteId);

        context.AddRequestTransform(transformContext =>
        {
            var proxyRequest = transformContext.ProxyRequest;
            proxyRequest.Headers.Remove("Cookie");

            if (transformContext.HttpContext.Items.TryGetValue(ItemKey, out var value)
                && value is string accessToken
                && accessToken.Length > 0)
            {
                proxyRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            TracePropagation.Apply(proxyRequest, transformContext.HttpContext);

            _logger.LogInformation(
                "Proxied {Path} cookieForwarded={CookieForwarded} bearerAttached={BearerAttached} correlationForwarded={CorrelationForwarded}",
                transformContext.HttpContext.Request.Path.Value,
                proxyRequest.Headers.Contains("Cookie"),
                proxyRequest.Headers.Authorization is not null,
                proxyRequest.Headers.Contains(CorrelationIdMiddleware.HeaderName));
            return ValueTask.CompletedTask;
        });
    }

    public void ValidateRoute(TransformRouteValidationContext context)
    {
    }

    public void ValidateCluster(TransformClusterValidationContext context)
    {
    }

    internal static bool ForwardsUserAccessToken(string? policy)
    {
        return string.Equals(policy, "RequireAuth", StringComparison.Ordinal)
            || string.Equals(policy, "RequiresRupeeWise", StringComparison.Ordinal);
    }
}
