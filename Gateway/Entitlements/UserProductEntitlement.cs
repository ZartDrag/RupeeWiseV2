namespace Gateway.Entitlements;

public sealed class UserProductEntitlement
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public string Role { get; set; } = string.Empty;

    public DateTimeOffset GrantedAt { get; set; }

    public Guid GrantedBy { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public Guid? RevokedBy { get; set; }
}
