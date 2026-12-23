namespace Gateway.Auth;

public sealed record BffMeResponse(
    string? UserId,
    string? Username,
    string? Name,
    string? Email,
    string[] Entitlements,
    bool PlatformAdmin);
