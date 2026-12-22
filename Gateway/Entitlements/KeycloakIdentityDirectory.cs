using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace Gateway.Entitlements;

public sealed class KeycloakIdentityDirectory : IIdentityDirectory
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly KeycloakAdminTokenCache _tokens;
    private readonly KeycloakProvisionerOptions _options;
    private readonly PlatformAdminOptions _platformAdmin;
    private readonly string _frontendClientId;
    private readonly ILogger<KeycloakIdentityDirectory> _logger;

    public KeycloakIdentityDirectory(
        IHttpClientFactory httpClientFactory,
        KeycloakAdminTokenCache tokens,
        IOptions<KeycloakProvisionerOptions> options,
        IOptions<PlatformAdminOptions> platformAdmin,
        IConfiguration configuration,
        ILogger<KeycloakIdentityDirectory> logger)
    {
        _httpClientFactory = httpClientFactory;
        _tokens = tokens;
        _options = options.Value;
        _platformAdmin = platformAdmin.Value;
        _frontendClientId = configuration["Authentication:OpenIdConnect:ClientId"] ?? "gateway-frontend";
        _logger = logger;
    }

    public async Task<IReadOnlyList<DirectoryUser>> SearchUsersAsync(string? search, CancellationToken cancellationToken)
    {
        var query = string.IsNullOrWhiteSpace(search)
            ? "max=50&briefRepresentation=true"
            : "max=50&briefRepresentation=true&search=" + Uri.EscapeDataString(search.Trim());
        var users = await GetAsync<List<KeycloakUser>>("users?" + query, cancellationToken) ?? [];
        return users
            .Where(user => Guid.TryParse(user.Id, out _))
            .Select(user => new DirectoryUser(
                Guid.Parse(user.Id!),
                user.Username ?? string.Empty,
                user.Email,
                user.FirstName,
                user.LastName,
                user.Enabled))
            .ToArray();
    }

    public async Task<DirectoryUser> CreateUserAsync(NewDirectoryUser user, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["username"] = user.Username,
            ["enabled"] = true,
            ["emailVerified"] = !string.IsNullOrWhiteSpace(user.Email),
            ["credentials"] = new JsonArray
            {
                new JsonObject
                {
                    ["type"] = "password",
                    ["value"] = user.Password,
                    ["temporary"] = false
                }
            }
        };
        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            body["email"] = user.Email;
        }

        if (!string.IsNullOrWhiteSpace(user.FirstName))
        {
            body["firstName"] = user.FirstName;
        }

        if (!string.IsNullOrWhiteSpace(user.LastName))
        {
            body["lastName"] = user.LastName;
        }

        using var response = await SendAsync(HttpMethod.Post, "users", body, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            throw new AdminOperationException(StatusCodes.Status409Conflict, "A user with that username already exists.");
        }

        await EnsureSuccess(response, "User creation");
        var location = response.Headers.Location
            ?? throw new AdminOperationException(StatusCodes.Status502BadGateway, "The identity service did not return the new user.");
        if (!location.IsAbsoluteUri)
        {
            location = new Uri(new Uri(_options.AdminBaseUrl.TrimEnd('/') + "/"), location);
        }

        var idText = location.Segments[^1].Trim('/');
        if (!Guid.TryParse(idText, out var id))
        {
            throw new AdminOperationException(StatusCodes.Status502BadGateway, "The identity service returned an unexpected user id.");
        }

        return new DirectoryUser(id, user.Username, user.Email, user.FirstName, user.LastName, true);
    }

    public async Task<bool> SetUserEnabledAsync(Guid userId, bool enabled, CancellationToken cancellationToken)
    {
        var user = await GetAsync<JsonObject>("users/" + userId, cancellationToken)
            ?? throw new AdminOperationException(StatusCodes.Status404NotFound, "The user does not exist.");
        var previous = user["enabled"]?.GetValue<bool>() ?? true;
        if (previous == enabled)
        {
            return previous;
        }

        user.Remove("credentials");
        user["enabled"] = enabled;
        using var response = await SendAsync(HttpMethod.Put, "users/" + userId, user, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new AdminOperationException(StatusCodes.Status404NotFound, "The user does not exist.");
        }

        await EnsureSuccess(response, "User update");
        return previous;
    }

    public async Task<bool> SetPlatformAdminAsync(Guid userId, bool enabled, CancellationToken cancellationToken)
    {
        var client = await RequireClientAsync(_platformAdmin.ClientId, cancellationToken);
        var role = await RequireRoleAsync(client.Id, _platformAdmin.Role, cancellationToken);
        var current = await GetAsync<List<KeycloakRole>>($"users/{userId}/role-mappings/clients/{client.Id}", cancellationToken) ?? [];
        var hasRole = current.Any(item => string.Equals(item.Name, role.Name, StringComparison.Ordinal));
        if (hasRole == enabled)
        {
            return false;
        }

        if (enabled)
        {
            await AddRolesAsync(userId, client.Id, [role], cancellationToken);
        }
        else
        {
            await RemoveRolesAsync(userId, client.Id, [role], cancellationToken);
        }

        return true;
    }

    public async Task<bool> IsPlatformAdminAsync(Guid userId, CancellationToken cancellationToken)
    {
        var client = await RequireClientAsync(_platformAdmin.ClientId, cancellationToken);
        var current = await GetAsync<List<KeycloakRole>>(
            $"users/{userId}/role-mappings/clients/{client.Id}",
            cancellationToken) ?? [];
        return current.Any(item => string.Equals(item.Name, _platformAdmin.Role, StringComparison.Ordinal));
    }

    public async Task<IReadOnlySet<Guid>> ListPlatformAdminIdsAsync(CancellationToken cancellationToken)
    {
        var client = await RequireClientAsync(_platformAdmin.ClientId, cancellationToken);
        var users = await GetAsync<List<KeycloakUser>>(
            $"clients/{Uri.EscapeDataString(client.Id)}/roles/{Uri.EscapeDataString(_platformAdmin.Role)}/users?max=500",
            cancellationToken) ?? [];
        return users
            .Select(user => Guid.TryParse(user.Id, out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .ToHashSet();
    }

    public async Task SetProductRoleAsync(Guid userId, string keycloakClientId, string role, CancellationToken cancellationToken)
    {
        if (!ProductCatalog.IsProductRole(role))
        {
            throw new AdminOperationException(StatusCodes.Status400BadRequest, "The product role must be user or admin.");
        }

        await EnsureProductClientAsync(keycloakClientId, cancellationToken);
        var client = await RequireClientAsync(keycloakClientId, cancellationToken);
        var roles = await ProductRolesAsync(client.Id, cancellationToken);
        var current = await GetAsync<List<KeycloakRole>>($"users/{userId}/role-mappings/clients/{client.Id}", cancellationToken) ?? [];
        var remove = current
            .Where(item => ProductCatalog.IsProductRole(item.Name) && !string.Equals(item.Name, role, StringComparison.Ordinal))
            .ToArray();
        if (remove.Length > 0)
        {
            await RemoveRolesAsync(userId, client.Id, remove, cancellationToken);
        }

        if (!current.Any(item => string.Equals(item.Name, role, StringComparison.Ordinal)))
        {
            await AddRolesAsync(userId, client.Id, [roles[role]], cancellationToken);
        }
    }

    public async Task RemoveProductRolesAsync(Guid userId, string keycloakClientId, CancellationToken cancellationToken)
    {
        var client = await FindClientAsync(keycloakClientId, cancellationToken);
        if (client is null)
        {
            return;
        }

        var current = await GetAsync<List<KeycloakRole>>($"users/{userId}/role-mappings/clients/{client.Id}", cancellationToken) ?? [];
        var remove = current.Where(item => ProductCatalog.IsProductRole(item.Name)).ToArray();
        if (remove.Length > 0)
        {
            await RemoveRolesAsync(userId, client.Id, remove, cancellationToken);
        }
    }

    public async Task EnsureProductClientAsync(string clientId, CancellationToken cancellationToken)
    {
        var client = await FindClientAsync(clientId, cancellationToken);
        if (client is null)
        {
            var created = new JsonObject
            {
                ["clientId"] = clientId,
                ["protocol"] = "openid-connect",
                ["publicClient"] = false,
                ["bearerOnly"] = true,
                ["standardFlowEnabled"] = false,
                ["implicitFlowEnabled"] = false,
                ["directAccessGrantsEnabled"] = false,
                ["serviceAccountsEnabled"] = false,
                ["enabled"] = true,
                ["fullScopeAllowed"] = true
            };
            using var response = await SendAsync(HttpMethod.Post, "clients", created, cancellationToken);
            if (response.StatusCode != HttpStatusCode.Conflict)
            {
                await EnsureSuccess(response, "Product client creation");
            }

            client = await RequireClientAsync(clientId, cancellationToken);
        }

        foreach (var roleName in new[] { "user", "admin" })
        {
            await EnsureRoleAsync(client.Id, roleName, cancellationToken);
        }

        await EnsureRoleMapperAsync(clientId, cancellationToken);
    }

    public async Task SetClientEnabledAsync(string clientId, bool enabled, CancellationToken cancellationToken)
    {
        var client = await RequireClientAsync(clientId, cancellationToken);
        var representation = await GetAsync<JsonObject>("clients/" + client.Id, cancellationToken)
            ?? throw new AdminOperationException(StatusCodes.Status404NotFound, "The product client does not exist.");
        representation["enabled"] = enabled;
        using var response = await SendAsync(HttpMethod.Put, "clients/" + client.Id, representation, cancellationToken);
        await EnsureSuccess(response, "Product client update");
    }

    private async Task EnsureRoleMapperAsync(string productClientId, CancellationToken cancellationToken)
    {
        var frontend = await FindClientAsync(_frontendClientId, cancellationToken);
        if (frontend is null)
        {
            _logger.LogWarning("Frontend client {ClientId} was not found, so the product role mapper was not added", _frontendClientId);
            return;
        }

        var mapperName = productClientId + "-roles";
        var mappers = await GetAsync<List<KeycloakMapper>>($"clients/{frontend.Id}/protocol-mappers/models", cancellationToken) ?? [];
        if (mappers.Any(mapper => string.Equals(mapper.Name, mapperName, StringComparison.Ordinal)))
        {
            return;
        }

        var body = new JsonObject
        {
            ["name"] = mapperName,
            ["protocol"] = "openid-connect",
            ["protocolMapper"] = "oidc-usermodel-client-role-mapper",
            ["config"] = new JsonObject
            {
                ["usermodel.clientRoleMapping.clientId"] = productClientId,
                ["claim.name"] = productClientId + "_roles",
                ["jsonType.label"] = "String",
                ["multivalued"] = "true",
                ["access.token.claim"] = "true",
                ["id.token.claim"] = "true",
                ["userinfo.token.claim"] = "true",
                ["introspection.token.claim"] = "true"
            }
        };
        using var response = await SendAsync(HttpMethod.Post, $"clients/{frontend.Id}/protocol-mappers/models", body, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            return;
        }

        await EnsureSuccess(response, "Product role mapper");
    }

    private async Task<Dictionary<string, KeycloakRole>> ProductRolesAsync(string clientUuid, CancellationToken cancellationToken)
    {
        var roles = new Dictionary<string, KeycloakRole>(StringComparer.Ordinal);
        foreach (var roleName in new[] { "user", "admin" })
        {
            roles[roleName] = await RequireRoleAsync(clientUuid, roleName, cancellationToken);
        }

        return roles;
    }

    private async Task EnsureRoleAsync(string clientUuid, string roleName, CancellationToken cancellationToken)
    {
        var existing = await FindRoleAsync(clientUuid, roleName, cancellationToken);
        if (existing is not null)
        {
            return;
        }

        using var response = await SendAsync(
            HttpMethod.Post,
            $"clients/{clientUuid}/roles",
            new JsonObject { ["name"] = roleName },
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            return;
        }

        await EnsureSuccess(response, "Product role creation");
    }

    private async Task<KeycloakRole> RequireRoleAsync(string clientUuid, string roleName, CancellationToken cancellationToken)
    {
        return await FindRoleAsync(clientUuid, roleName, cancellationToken)
            ?? throw new AdminOperationException(StatusCodes.Status502BadGateway, "The identity service is missing a required role.");
    }

    private async Task<KeycloakRole?> FindRoleAsync(string clientUuid, string roleName, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Get, $"clients/{clientUuid}/roles/{Uri.EscapeDataString(roleName)}", null, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccess(response, "Role lookup");
        return await response.Content.ReadFromJsonAsync<KeycloakRole>(JsonOptions, cancellationToken);
    }

    private async Task AddRolesAsync(Guid userId, string clientUuid, IReadOnlyList<KeycloakRole> roles, CancellationToken cancellationToken)
    {
        if (roles.Count == 0)
        {
            return;
        }

        using var response = await SendAsync(
            HttpMethod.Post,
            $"users/{userId}/role-mappings/clients/{clientUuid}",
            roles,
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new AdminOperationException(StatusCodes.Status404NotFound, "The user does not exist.");
        }

        await EnsureSuccess(response, "Role assignment");
    }

    private async Task RemoveRolesAsync(Guid userId, string clientUuid, IReadOnlyList<KeycloakRole> roles, CancellationToken cancellationToken)
    {
        if (roles.Count == 0)
        {
            return;
        }

        using var response = await SendAsync(
            HttpMethod.Delete,
            $"users/{userId}/role-mappings/clients/{clientUuid}",
            roles,
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return;
        }

        await EnsureSuccess(response, "Role removal");
    }

    private async Task<KeycloakClient> RequireClientAsync(string clientId, CancellationToken cancellationToken)
    {
        return await FindClientAsync(clientId, cancellationToken)
            ?? throw new AdminOperationException(StatusCodes.Status404NotFound, "The identity client does not exist.");
    }

    private async Task<KeycloakClient?> FindClientAsync(string clientId, CancellationToken cancellationToken)
    {
        var clients = await GetAsync<List<KeycloakClient>>("clients?clientId=" + Uri.EscapeDataString(clientId), cancellationToken) ?? [];
        return clients.FirstOrDefault(client => string.Equals(client.ClientId, clientId, StringComparison.Ordinal));
    }

    private async Task<T?> GetAsync<T>(string relativeUrl, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Get, relativeUrl, null, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return default;
        }

        await EnsureSuccess(response, "Identity lookup");
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string relativeUrl, object? body, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.AdminBaseUrl))
        {
            throw new AdminOperationException(StatusCodes.Status500InternalServerError, "The identity provisioner is not configured.");
        }

        var token = await _tokens.GetAsync(cancellationToken);
        var response = await SendOnceAsync(method, relativeUrl, body, token, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        response.Dispose();
        token = await _tokens.GetAsync(force: true, cancellationToken);
        return await SendOnceAsync(method, relativeUrl, body, token, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendOnceAsync(
        HttpMethod method,
        string relativeUrl,
        object? body,
        string token,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("keycloak");
        var request = new HttpRequestMessage(method, _options.AdminBaseUrl.TrimEnd('/') + "/" + relativeUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonOptions);
        }

        return await client.SendAsync(request, cancellationToken);
    }

    private static async Task EnsureSuccess(HttpResponseMessage response, string action)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string? detail = null;
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<JsonObject>();
            detail = payload?["errorMessage"]?.GetValue<string>();
        }
        catch (JsonException)
        {
            detail = null;
        }

        var status = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => StatusCodes.Status400BadRequest,
            HttpStatusCode.NotFound => StatusCodes.Status404NotFound,
            HttpStatusCode.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status502BadGateway
        };
        var message = string.IsNullOrWhiteSpace(detail) ? action + " failed." : detail.Trim();
        if (message.Length > 200)
        {
            message = message[..200];
        }

        throw new AdminOperationException(status, message);
    }

    private sealed class KeycloakUser
    {
        public string? Id { get; set; }
        public string? Username { get; set; }
        public string? Email { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public bool Enabled { get; set; }
    }

    private sealed class KeycloakClient
    {
        public string Id { get; set; } = string.Empty;
        public string? ClientId { get; set; }
    }

    private sealed class KeycloakRole
    {
        public string Id { get; set; } = string.Empty;
        public string? Name { get; set; }
    }

    private sealed class KeycloakMapper
    {
        public string? Name { get; set; }
    }
}
