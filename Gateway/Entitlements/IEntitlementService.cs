namespace Gateway.Entitlements;

public sealed record EntitlementView(string ProductCode, string Role, DateTimeOffset GrantedAt);

public sealed record AuditView(
    long Id,
    DateTimeOffset OccurredAt,
    Guid ActorUserId,
    string Action,
    Guid? TargetUserId,
    string? ProductCode,
    string? PreviousState,
    string? NewState,
    string? Reason,
    string? Detail);

public sealed record ProductView(Guid Id, string Code, string Name, bool IsActive, DateTimeOffset CreatedAt);

public interface IEntitlementService
{
    Task<DirectoryUser> CreateUserAsync(Guid actorUserId, NewDirectoryUser user, string? reason, CancellationToken cancellationToken);

    Task SetUserEnabledAsync(Guid actorUserId, Guid targetUserId, bool enabled, string? reason, CancellationToken cancellationToken);

    Task SetPlatformAdminAsync(Guid actorUserId, Guid targetUserId, bool enabled, string? reason, CancellationToken cancellationToken);

    Task<ProductView> CreateProductAsync(Guid actorUserId, string code, string name, string? reason, CancellationToken cancellationToken);

    Task SetProductEnabledAsync(Guid actorUserId, string code, bool enabled, string? reason, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductView>> ListProductsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<EntitlementView>> ListEntitlementsAsync(Guid targetUserId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<EntitlementView>>> ListActiveEntitlementsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);

    Task GrantAsync(Guid actorUserId, Guid targetUserId, string productCode, string role, string? reason, CancellationToken cancellationToken);

    Task RevokeAsync(Guid actorUserId, Guid targetUserId, string productCode, string? reason, CancellationToken cancellationToken);

    Task<IReadOnlyList<AuditView>> SearchAuditAsync(string? search, int take, CancellationToken cancellationToken);
}
