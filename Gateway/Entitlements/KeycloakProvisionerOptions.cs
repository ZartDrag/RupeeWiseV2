namespace Gateway.Entitlements;

public sealed class KeycloakProvisionerOptions
{
    public const string SectionName = "Keycloak:Provisioner";

    public string TokenEndpoint { get; set; } = string.Empty;

    public string AdminBaseUrl { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;
}
