using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Gateway.Observability;

public sealed class KeycloakDiscoveryHealthCheck : IHealthCheck
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public KeycloakDiscoveryHealthCheck(IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        var authority = _configuration["Authentication:OpenIdConnect:Authority"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(authority))
        {
            return HealthCheckResult.Unhealthy("The OpenID authority is not configured.");
        }

        try
        {
            var client = _httpClientFactory.CreateClient("keycloak-health");
            using var response = await client.GetAsync(authority + "/.well-known/openid-configuration", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return HealthCheckResult.Unhealthy("Keycloak discovery is not available.");
            }

            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return HealthCheckResult.Unhealthy("Keycloak discovery is not available.");
        }
    }
}

public sealed class RupeeWiseUpstreamHealthCheck : IHealthCheck
{
    public const string AddressKey = "ReverseProxy:Clusters:rupeewise-service-cluster:Destinations:destination1:Address";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public RupeeWiseUpstreamHealthCheck(IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        var address = _configuration[AddressKey]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(address))
        {
            return HealthCheckResult.Unhealthy("The RupeeWise upstream address is not configured.");
        }

        try
        {
            var client = _httpClientFactory.CreateClient("rupeewise-health");
            using var response = await client.GetAsync(address + "/health", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return HealthCheckResult.Unhealthy("RupeeWise liveness is not available.");
            }

            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return HealthCheckResult.Unhealthy("RupeeWise liveness is not available.");
        }
    }
}
