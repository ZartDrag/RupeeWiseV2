namespace Gateway.Entitlements;

public static class ProductCatalog
{
    public static readonly Guid RupeeWiseId = Guid.Parse("8f4e2c10-6b3a-4d59-9c71-2a6e0f5b8d34");

    public static readonly DateTimeOffset SeededAt = new(2026, 12, 19, 0, 0, 0, TimeSpan.Zero);

    public static bool IsProductRole(string? role) => role is "user" or "admin";
}
