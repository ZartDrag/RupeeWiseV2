namespace Gateway.Entitlements;

public sealed class Product
{
    public const string RupeeWiseCode = "rupeewise";

    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string KeycloakClientId { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<UserProductEntitlement> Entitlements { get; set; } = new List<UserProductEntitlement>();
}
