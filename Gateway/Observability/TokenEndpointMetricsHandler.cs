namespace Gateway.Observability;

public sealed class TokenEndpointMetricsHandler : DelegatingHandler
{
    private readonly GatewayMetrics _metrics;

    public TokenEndpointMetricsHandler(GatewayMetrics metrics)
    {
        _metrics = metrics;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var grant = await ReadGrantType(request, cancellationToken);
        var response = await base.SendAsync(request, cancellationToken);
        if (grant is not null)
        {
            _metrics.RecordTokenEndpoint(grant, response.IsSuccessStatusCode);
        }

        return response;
    }

    private static async Task<string?> ReadGrantType(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Content is null
            || request.RequestUri is null
            || !HttpMethods.IsPost(request.Method.Method)
            || !request.RequestUri.AbsolutePath.EndsWith("/protocol/openid-connect/token", StringComparison.Ordinal))
        {
            return null;
        }

        var body = await request.Content.ReadAsStringAsync(cancellationToken);
        var mediaType = request.Content.Headers.ContentType?.MediaType ?? "application/x-www-form-urlencoded";
        request.Content = new StringContent(body, System.Text.Encoding.UTF8, mediaType);
        foreach (var part in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            if (pair.Length == 2 && string.Equals(Uri.UnescapeDataString(pair[0]), "grant_type", StringComparison.Ordinal))
            {
                return Uri.UnescapeDataString(pair[1]);
            }
        }

        return "unknown";
    }
}
