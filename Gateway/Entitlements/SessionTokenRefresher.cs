using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Gateway.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Entitlements;

public sealed class SessionTokenRefresher
{
    private readonly GatewayDbContext _database;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IDataProtector _protector;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SessionTokenRefresher> _logger;
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> RefreshLocks = new();

    public SessionTokenRefresher(
        GatewayDbContext database,
        IHttpClientFactory httpClientFactory,
        IDataProtectionProvider dataProtection,
        IConfiguration configuration,
        ILogger<SessionTokenRefresher> logger)
    {
        _database = database;
        _httpClientFactory = httpClientFactory;
        _protector = dataProtection.CreateProtector(AuthTicketProtection.Purpose);
        _configuration = configuration;
        _logger = logger;
    }

    public async Task RefreshUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var gate = RefreshLocks.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            await RefreshUserCoreAsync(userId, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task RefreshUserCoreAsync(Guid userId, CancellationToken cancellationToken)
    {
        var records = await _database.AuthTickets
            .Where(ticket => ticket.Scheme == AuthSchemes.UserCookie
                && (ticket.UserId == userId || ticket.UserId == null))
            .ToListAsync(cancellationToken);

        var refreshed = 0;
        var failed = 0;
        foreach (var record in records)
        {
            AuthenticationTicket ticket;
            try
            {
                var bytes = _protector.Unprotect(record.Value);
                var restored = TicketSerializer.Default.Deserialize(bytes);
                if (restored is null)
                {
                    continue;
                }

                ticket = restored;
            }
            catch (Exception exception) when (exception is System.Security.Cryptography.CryptographicException or FormatException)
            {
                continue;
            }

            var subject = ticket.Principal.FindFirst("sub")?.Value;
            if (!Guid.TryParse(subject, out var ticketUserId))
            {
                continue;
            }

            record.UserId = ticketUserId;
            if (ticketUserId != userId)
            {
                continue;
            }

            var refreshToken = ticket.Properties.GetTokenValue("refresh_token");
            if (string.IsNullOrEmpty(refreshToken))
            {
                failed++;
                _logger.LogWarning("Session refresh skipped because the refresh token is missing for user {UserId}", userId);
                continue;
            }

            var renewed = await RefreshAsync(refreshToken, cancellationToken);
            if (renewed is null)
            {
                failed++;
                _logger.LogWarning("Session refresh failed for user {UserId}", userId);
                continue;
            }

            ReplaceToken(ticket.Properties, "access_token", renewed.AccessToken);
            ReplaceToken(ticket.Properties, "expires_at", renewed.ExpiresAt);
            if (!string.IsNullOrEmpty(renewed.RefreshToken))
            {
                ReplaceToken(ticket.Properties, "refresh_token", renewed.RefreshToken);
            }

            if (!string.IsNullOrEmpty(renewed.IdToken))
            {
                ReplaceToken(ticket.Properties, "id_token", renewed.IdToken);
            }

            record.Value = _protector.Protect(TicketSerializer.Default.Serialize(ticket));
            record.ExpiresUtc = ticket.Properties.ExpiresUtc ?? record.ExpiresUtc;
            refreshed++;
        }

        await _database.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Session refresh for user {UserId} updated {Refreshed} ticket(s) and failed {Failed}",
            userId,
            refreshed,
            failed);
    }

    private async Task<RenewedToken?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var authority = _configuration["Authentication:OpenIdConnect:Authority"]?.TrimEnd('/');
        var clientId = _configuration["Authentication:OpenIdConnect:ClientId"];
        var clientSecret = _configuration["Authentication:OpenIdConnect:ClientSecret"];
        if (string.IsNullOrWhiteSpace(authority) || string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            return null;
        }

        using var client = _httpClientFactory.CreateClient("keycloak");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret
        });
        using var response = await client.PostAsync(authority + "/protocol/openid-connect/token", content, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var payload = await response.Content.ReadFromJsonAsync<TokenPayload>(cancellationToken);
        if (string.IsNullOrEmpty(payload?.AccessToken))
        {
            return null;
        }

        var expiresAt = DateTime.UtcNow
            .AddSeconds(Math.Max(payload.ExpiresIn, 1))
            .ToString("o", CultureInfo.InvariantCulture);
        return new RenewedToken(payload.AccessToken, payload.RefreshToken, payload.IdToken, expiresAt);
    }

    private static void ReplaceToken(AuthenticationProperties properties, string name, string value)
    {
        var tokens = properties.GetTokens().ToList();
        Upsert(tokens, name, value);
        // Duende stores a second copy suffixed with the challenge scheme when
        // UseChallengeSchemeScopedTokens is on, and reads that copy first.
        Upsert(tokens, name + "||" + AuthSchemes.UserOidc, value);
        properties.StoreTokens(tokens);
    }

    private static void Upsert(List<AuthenticationToken> tokens, string name, string value)
    {
        var index = tokens.FindIndex(token => string.Equals(token.Name, name, StringComparison.Ordinal));
        var item = new AuthenticationToken { Name = name, Value = value };
        if (index >= 0)
        {
            tokens[index] = item;
        }
        else
        {
            tokens.Add(item);
        }
    }

    private sealed record RenewedToken(string AccessToken, string? RefreshToken, string? IdToken, string ExpiresAt);

    private sealed class TokenPayload
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; }

        [JsonPropertyName("id_token")]
        public string? IdToken { get; set; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
