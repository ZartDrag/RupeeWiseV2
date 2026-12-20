using System.Security.Claims;
using System.Text.Json;

namespace RupeeWise.Server.Auth;

public static class RupeeWiseAccess
{
    public const string Policy = "RequireRupeeWise";
    public const string ClaimType = "rupeewise_roles";

    public static bool HasProductRole(ClaimsPrincipal user)
    {
        foreach (var claim in user.FindAll(ClaimType))
        {
            if (IsProductRole(claim.Value))
            {
                return true;
            }

            if (claim.Value.Length > 0 && claim.Value[0] == '[')
            {
                try
                {
                    var items = JsonSerializer.Deserialize<string[]>(claim.Value);
                    if (items is not null && items.Any(IsProductRole))
                    {
                        return true;
                    }
                }
                catch (JsonException)
                {
                }
            }
        }

        return false;
    }

    private static bool IsProductRole(string? value) => value is "user" or "admin";
}
