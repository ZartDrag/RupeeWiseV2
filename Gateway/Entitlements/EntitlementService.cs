using System.Text.RegularExpressions;
using Gateway.Observability;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gateway.Entitlements;

public sealed partial class EntitlementService : IEntitlementService
{
    private readonly GatewayDbContext _database;
    private readonly IIdentityDirectory _directory;
    private readonly SessionTokenRefresher _refresher;
    private readonly ILogger<EntitlementService> _logger;
    private readonly GatewayMetrics _metrics;

    public EntitlementService(
        GatewayDbContext database,
        IIdentityDirectory directory,
        SessionTokenRefresher refresher,
        ILogger<EntitlementService> logger,
        GatewayMetrics metrics)
    {
        _database = database;
        _directory = directory;
        _refresher = refresher;
        _logger = logger;
        _metrics = metrics;
    }

    public async Task<DirectoryUser> CreateUserAsync(Guid actorUserId, NewDirectoryUser user, string? reason, CancellationToken cancellationToken)
    {
        ValidateUsername(user.Username);
        if (string.IsNullOrWhiteSpace(user.Password) || user.Password.Length < 8)
        {
            throw new AdminOperationException(StatusCodes.Status400BadRequest, "The password must be at least 8 characters.");
        }

        if (!string.IsNullOrWhiteSpace(user.Email) && !user.Email.Contains('@'))
        {
            throw new AdminOperationException(StatusCodes.Status400BadRequest, "The email address is not valid.");
        }

        var created = await _directory.CreateUserAsync(user, cancellationToken);
        await WriteAuditAsync(
            actorUserId,
            "UserCreated",
            created.Id,
            null,
            "absent",
            "enabled",
            reason,
            created.Username,
            cancellationToken);
        LogAction("UserCreated", actorUserId, created.Id, null);
        return created;
    }

    public async Task SetUserEnabledAsync(Guid actorUserId, Guid targetUserId, bool enabled, string? reason, CancellationToken cancellationToken)
    {
        var previous = await _directory.SetUserEnabledAsync(targetUserId, enabled, cancellationToken);
        if (previous == enabled)
        {
            return;
        }

        var state = enabled ? "enabled" : "disabled";
        try
        {
            await WriteAuditAsync(
                actorUserId,
                enabled ? "UserEnabled" : "UserDisabled",
                targetUserId,
                null,
                previous ? "enabled" : "disabled",
                state,
                reason,
                null,
                cancellationToken);
        }
        catch (DbUpdateException)
        {
            _database.ChangeTracker.Clear();
            await RestoreUserEnabledAsync(targetUserId, previous, cancellationToken);
            throw;
        }

        LogAction(enabled ? "UserEnabled" : "UserDisabled", actorUserId, targetUserId, null);
    }

    public async Task SetPlatformAdminAsync(Guid actorUserId, Guid targetUserId, bool enabled, string? reason, CancellationToken cancellationToken)
    {
        var changed = await _directory.SetPlatformAdminAsync(targetUserId, enabled, cancellationToken);
        if (!changed)
        {
            return;
        }

        try
        {
            await WriteAuditAsync(
                actorUserId,
                enabled ? "PlatformAdminGranted" : "PlatformAdminRevoked",
                targetUserId,
                null,
                enabled ? "absent" : "platform-admin",
                enabled ? "platform-admin" : "absent",
                reason,
                null,
                cancellationToken);
        }
        catch (DbUpdateException)
        {
            _database.ChangeTracker.Clear();
            await RestorePlatformAdminAsync(targetUserId, !enabled, cancellationToken);
            throw;
        }

        LogAction(enabled ? "PlatformAdminGranted" : "PlatformAdminRevoked", actorUserId, targetUserId, null);
    }

    public async Task<ProductView> CreateProductAsync(Guid actorUserId, string code, string name, string? reason, CancellationToken cancellationToken)
    {
        var productCode = NormalizeCode(code);
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 128)
        {
            throw new AdminOperationException(StatusCodes.Status400BadRequest, "The product name is required.");
        }

        var existing = await _database.Products.SingleOrDefaultAsync(product => product.Code == productCode, cancellationToken);
        if (existing is not null)
        {
            throw new AdminOperationException(StatusCodes.Status409Conflict, "That product already exists.");
        }

        await _directory.EnsureProductClientAsync(productCode, cancellationToken);
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Code = productCode,
            Name = name.Trim(),
            KeycloakClientId = productCode,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _database.Products.Add(product);
        AddAudit(actorUserId, "ProductCreated", null, productCode, "absent", "active", reason, product.Name);
        try
        {
            await _database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            throw new AdminOperationException(StatusCodes.Status409Conflict, "That product already exists.");
        }

        LogAction("ProductCreated", actorUserId, null, productCode);
        return ToView(product);
    }

    public async Task SetProductEnabledAsync(Guid actorUserId, string code, bool enabled, string? reason, CancellationToken cancellationToken)
    {
        var product = await RequireProductAsync(code, cancellationToken);
        if (product.IsActive == enabled)
        {
            return;
        }

        await _directory.SetClientEnabledAsync(product.KeycloakClientId, enabled, cancellationToken);
        product.IsActive = enabled;
        AddAudit(
            actorUserId,
            enabled ? "ProductEnabled" : "ProductDisabled",
            null,
            product.Code,
            enabled ? "disabled" : "active",
            enabled ? "active" : "disabled",
            reason,
            product.Name);
        try
        {
            await _database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _database.ChangeTracker.Clear();
            await RestoreClientEnabledAsync(product.KeycloakClientId, !enabled, cancellationToken);
            throw;
        }

        LogAction(enabled ? "ProductEnabled" : "ProductDisabled", actorUserId, null, product.Code);
        if (!enabled)
        {
            var holders = await _database.UserProductEntitlements
                .Where(entitlement => entitlement.ProductId == product.Id && entitlement.RevokedAt == null)
                .Select(entitlement => entitlement.UserId)
                .Distinct()
                .ToListAsync(cancellationToken);
            foreach (var holder in holders)
            {
                await RefreshQuietlyAsync(holder, cancellationToken);
            }
        }
    }

    public async Task<IReadOnlyList<ProductView>> ListProductsAsync(CancellationToken cancellationToken)
    {
        var products = await _database.Products
            .OrderBy(product => product.Code)
            .ToListAsync(cancellationToken);
        return products.Select(ToView).ToArray();
    }

    public async Task<IReadOnlyList<EntitlementView>> ListEntitlementsAsync(Guid targetUserId, CancellationToken cancellationToken)
    {
        return await _database.UserProductEntitlements
            .Where(entitlement => entitlement.UserId == targetUserId && entitlement.RevokedAt == null)
            .OrderBy(entitlement => entitlement.Product.Code)
            .Select(entitlement => new EntitlementView(entitlement.Product.Code, entitlement.Role, entitlement.GrantedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<EntitlementView>>> ListActiveEntitlementsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return new Dictionary<Guid, IReadOnlyList<EntitlementView>>();
        }

        var rows = await _database.UserProductEntitlements
            .Where(entitlement => ids.Contains(entitlement.UserId) && entitlement.RevokedAt == null)
            .OrderBy(entitlement => entitlement.Product.Code)
            .Select(entitlement => new
            {
                entitlement.UserId,
                entitlement.Product.Code,
                entitlement.Role,
                entitlement.GrantedAt
            })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(row => row.UserId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<EntitlementView>)group
                    .Select(row => new EntitlementView(row.Code, row.Role, row.GrantedAt))
                    .ToArray());
    }

    public async Task GrantAsync(
        Guid actorUserId,
        Guid targetUserId,
        string productCode,
        string role,
        string? reason,
        CancellationToken cancellationToken)
    {
        if (!ProductCatalog.IsProductRole(role))
        {
            throw new AdminOperationException(StatusCodes.Status400BadRequest, "The product role must be user or admin.");
        }

        var product = await RequireProductAsync(productCode, cancellationToken);
        if (!product.IsActive)
        {
            throw new AdminOperationException(StatusCodes.Status400BadRequest, "The product is disabled.");
        }

        var active = await ActiveEntitlementAsync(targetUserId, product.Id, cancellationToken);
        if (active is not null && active.Role == role)
        {
            return;
        }

        var previous = active?.Role;
        await _directory.SetProductRoleAsync(targetUserId, product.KeycloakClientId, role, cancellationToken);
        try
        {
            await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);
            var now = DateTimeOffset.UtcNow;
            if (active is not null)
            {
                active.RevokedAt = now;
                active.RevokedBy = actorUserId;
                AddAudit(actorUserId, "Revoke", targetUserId, product.Code, previous, "none", reason, null);
            }

            _database.UserProductEntitlements.Add(new UserProductEntitlement
            {
                Id = Guid.NewGuid(),
                UserId = targetUserId,
                ProductId = product.Id,
                Role = role,
                GrantedAt = now,
                GrantedBy = actorUserId
            });
            AddAudit(actorUserId, "Grant", targetUserId, product.Code, previous ?? "none", role, reason, null);
            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            _database.ChangeTracker.Clear();
            if (IsUniqueViolation(exception))
            {
                var current = await ActiveEntitlementAsync(targetUserId, product.Id, cancellationToken);
                if (current is not null && current.Role == role)
                {
                    await RefreshQuietlyAsync(targetUserId, cancellationToken);
                    return;
                }
            }

            await CompensateRoleAsync(targetUserId, product.KeycloakClientId, previous, cancellationToken);
            throw;
        }

        LogAction("Grant", actorUserId, targetUserId, product.Code);
        await RefreshQuietlyAsync(targetUserId, cancellationToken);
    }

    public async Task RevokeAsync(Guid actorUserId, Guid targetUserId, string productCode, string? reason, CancellationToken cancellationToken)
    {
        var product = await RequireProductAsync(productCode, cancellationToken);
        var active = await ActiveEntitlementAsync(targetUserId, product.Id, cancellationToken);
        if (active is null)
        {
            return;
        }

        var previous = active.Role;
        await _directory.RemoveProductRolesAsync(targetUserId, product.KeycloakClientId, cancellationToken);
        try
        {
            await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);
            active.RevokedAt = DateTimeOffset.UtcNow;
            active.RevokedBy = actorUserId;
            AddAudit(actorUserId, "Revoke", targetUserId, product.Code, previous, "none", reason, null);
            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _database.ChangeTracker.Clear();
            await CompensateRoleAsync(targetUserId, product.KeycloakClientId, previous, cancellationToken);
            throw;
        }

        LogAction("Revoke", actorUserId, targetUserId, product.Code);
        await RefreshQuietlyAsync(targetUserId, cancellationToken);
    }

    public async Task<IReadOnlyList<AuditView>> SearchAuditAsync(string? search, int take, CancellationToken cancellationToken)
    {
        var limit = Math.Clamp(take, 1, 200);
        var query = _database.AuditLog.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(entry =>
                entry.Action.Contains(term)
                || (entry.ProductCode != null && entry.ProductCode.Contains(term))
                || (entry.Detail != null && entry.Detail.Contains(term))
                || (entry.PreviousState != null && entry.PreviousState.Contains(term))
                || (entry.NewState != null && entry.NewState.Contains(term))
                || (entry.Reason != null && entry.Reason.Contains(term)));
        }

        return await query
            .OrderByDescending(entry => entry.OccurredAt)
            .ThenByDescending(entry => entry.Id)
            .Take(limit)
            .Select(entry => new AuditView(
                entry.Id,
                entry.OccurredAt,
                entry.ActorUserId,
                entry.Action,
                entry.TargetUserId,
                entry.ProductCode,
                entry.PreviousState,
                entry.NewState,
                entry.Reason,
                entry.Detail))
            .ToListAsync(cancellationToken);
    }

    private async Task RefreshQuietlyAsync(Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            await _refresher.RefreshUserAsync(userId, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Session refresh failed for user {UserId}", userId);
        }
    }

    private async Task RestoreUserEnabledAsync(Guid targetUserId, bool previous, CancellationToken cancellationToken)
    {
        try
        {
            await _directory.SetUserEnabledAsync(targetUserId, previous, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "User enabled compensation failed for user {UserId}", targetUserId);
        }
    }

    private async Task RestorePlatformAdminAsync(Guid targetUserId, bool enabled, CancellationToken cancellationToken)
    {
        try
        {
            await _directory.SetPlatformAdminAsync(targetUserId, enabled, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Platform admin compensation failed for user {UserId}", targetUserId);
        }
    }

    private async Task RestoreClientEnabledAsync(string keycloakClientId, bool enabled, CancellationToken cancellationToken)
    {
        try
        {
            await _directory.SetClientEnabledAsync(keycloakClientId, enabled, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Product client compensation failed for client {ClientId}", keycloakClientId);
        }
    }

    private async Task CompensateRoleAsync(Guid targetUserId, string keycloakClientId, string? previousRole, CancellationToken cancellationToken)
    {
        try
        {
            if (previousRole is null)
            {
                await _directory.RemoveProductRolesAsync(targetUserId, keycloakClientId, cancellationToken);
            }
            else
            {
                await _directory.SetProductRoleAsync(targetUserId, keycloakClientId, previousRole, cancellationToken);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Role compensation failed for user {UserId} on client {ClientId}",
                targetUserId,
                keycloakClientId);
        }
    }

    private async Task<Product> RequireProductAsync(string code, CancellationToken cancellationToken)
    {
        var productCode = NormalizeCode(code);
        return await _database.Products.SingleOrDefaultAsync(product => product.Code == productCode, cancellationToken)
            ?? throw new AdminOperationException(StatusCodes.Status404NotFound, "The product does not exist.");
    }

    private Task<UserProductEntitlement?> ActiveEntitlementAsync(Guid userId, Guid productId, CancellationToken cancellationToken)
    {
        return _database.UserProductEntitlements.SingleOrDefaultAsync(
            entitlement => entitlement.UserId == userId && entitlement.ProductId == productId && entitlement.RevokedAt == null,
            cancellationToken);
    }

    private async Task WriteAuditAsync(
        Guid actorUserId,
        string action,
        Guid? targetUserId,
        string? productCode,
        string? previousState,
        string? newState,
        string? reason,
        string? detail,
        CancellationToken cancellationToken)
    {
        AddAudit(actorUserId, action, targetUserId, productCode, previousState, newState, reason, detail);
        await _database.SaveChangesAsync(cancellationToken);
    }

    private void AddAudit(
        Guid actorUserId,
        string action,
        Guid? targetUserId,
        string? productCode,
        string? previousState,
        string? newState,
        string? reason,
        string? detail)
    {
        _database.AuditLog.Add(new AuditEntry
        {
            OccurredAt = DateTimeOffset.UtcNow,
            ActorUserId = actorUserId,
            Action = action,
            TargetUserId = targetUserId,
            ProductCode = productCode,
            PreviousState = previousState,
            NewState = newState,
            Reason = Clean(reason),
            Detail = Clean(detail)
        });
    }

    private void LogAction(string action, Guid actorUserId, Guid? targetUserId, string? productCode)
    {
        _metrics.RecordAdminAction(action);
        _logger.LogInformation(
            "Admin action {Action} actor {ActorUserId} target {TargetUserId} product {ProductCode}",
            action,
            actorUserId,
            targetUserId,
            productCode);
    }

    private static ProductView ToView(Product product)
    {
        return new ProductView(product.Id, product.Code, product.Name, product.IsActive, product.CreatedAt);
    }

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= 500 ? trimmed : trimmed[..500];
    }

    private static void ValidateUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length < 3 || username.Length > 64 || username.Any(char.IsWhiteSpace))
        {
            throw new AdminOperationException(StatusCodes.Status400BadRequest, "The username must be 3 to 64 characters without spaces.");
        }
    }

    private static string NormalizeCode(string code)
    {
        var normalized = code.Trim().ToLowerInvariant();
        if (!ProductCodePattern().IsMatch(normalized))
        {
            throw new AdminOperationException(StatusCodes.Status400BadRequest, "The product code must be 2 to 32 lowercase letters, digits, or hyphens.");
        }

        return normalized;
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgres && postgres.SqlState == PostgresErrorCodes.UniqueViolation;
    }

    [GeneratedRegex("^[a-z][a-z0-9-]{1,31}$")]
    private static partial Regex ProductCodePattern();
}
