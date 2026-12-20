namespace Gateway.Entitlements;

public sealed class PlatformAdminOptions
{
    public const string SectionName = "PlatformAdmin";

    public string Role { get; set; } = "platform-admin";

    public string ClientId { get; set; } = "gateway-admin";
}
