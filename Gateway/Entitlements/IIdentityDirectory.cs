namespace Gateway.Entitlements;

public sealed record DirectoryUser(
    Guid Id,
    string Username,
    string? Email,
    string? FirstName,
    string? LastName,
    bool Enabled);

public sealed record NewDirectoryUser(
    string Username,
    string? Email,
    string? FirstName,
    string? LastName,
    string Password);

public interface IIdentityDirectory
{
    Task<IReadOnlyList<DirectoryUser>> SearchUsersAsync(string? search, CancellationToken cancellationToken);

    Task<DirectoryUser> CreateUserAsync(NewDirectoryUser user, CancellationToken cancellationToken);

    Task<bool> SetUserEnabledAsync(Guid userId, bool enabled, CancellationToken cancellationToken);

    Task<bool> SetPlatformAdminAsync(Guid userId, bool enabled, CancellationToken cancellationToken);

    Task<bool> IsPlatformAdminAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlySet<Guid>> ListPlatformAdminIdsAsync(CancellationToken cancellationToken);

    Task SetProductRoleAsync(Guid userId, string keycloakClientId, string role, CancellationToken cancellationToken);

    Task RemoveProductRolesAsync(Guid userId, string keycloakClientId, CancellationToken cancellationToken);

    Task EnsureProductClientAsync(string clientId, CancellationToken cancellationToken);

    Task SetClientEnabledAsync(string clientId, bool enabled, CancellationToken cancellationToken);
}
