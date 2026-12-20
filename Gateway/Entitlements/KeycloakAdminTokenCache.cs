using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Gateway.Entitlements;

public sealed class KeycloakAdminTokenCache
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly KeycloakProvisionerOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _token;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    public KeycloakAdminTokenCache(IHttpClientFactory httpClientFactory, IOptions<KeycloakProvisionerOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public Task<string> GetAsync(CancellationToken cancellationToken)
    {
        return GetAsync(force: false, cancellationToken);
    }

    public async Task<string> GetAsync(bool force, CancellationToken cancellationToken)
    {
        if (!force && _token is not null && _expiresAt > DateTimeOffset.UtcNow.AddSeconds(30))
        {
            return _token;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!force && _token is not null && _expiresAt > DateTimeOffset.UtcNow.AddSeconds(30))
            {
                return _token;
            }

            if (string.IsNullOrWhiteSpace(_options.ClientSecret)
                || string.IsNullOrWhiteSpace(_options.TokenEndpoint)
                || string.IsNullOrWhiteSpace(_options.ClientId))
            {
                throw new AdminOperationException(StatusCodes.Status500InternalServerError, "The identity provisioner is not configured.");
            }

            using var client = _httpClientFactory.CreateClient("keycloak");
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = _options.ClientId,
                ["client_secret"] = _options.ClientSecret
            });
            using var response = await client.PostAsync(_options.TokenEndpoint, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new AdminOperationException(StatusCodes.Status502BadGateway, "The identity service rejected the provisioner sign-in.");
            }

            var payload = await response.Content.ReadFromJsonAsync<TokenPayload>(cancellationToken);
            if (string.IsNullOrEmpty(payload?.AccessToken))
            {
                throw new AdminOperationException(StatusCodes.Status502BadGateway, "The identity service did not return a provisioner token.");
            }

            _token = payload.AccessToken;
            _expiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(payload.ExpiresIn, 60));
            return _token;
        }
        finally
        {
            _gate.Release();
        }
    }

    private sealed class TokenPayload
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
