namespace Gateway.Auth;

public static class LocalReturnUrl
{
    public static string Normalize(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl)
            || !returnUrl.StartsWith('/')
            || returnUrl.StartsWith("//", StringComparison.Ordinal)
            || returnUrl.Contains('\\')
            || returnUrl.Contains("://", StringComparison.Ordinal))
        {
            return "/";
        }

        return returnUrl;
    }

    public static string SignedInRedirect(string? returnUrl)
    {
        return "/bff/signed-in?returnUrl=" + Uri.EscapeDataString(Normalize(returnUrl));
    }

    public static string NormalizeAdmin(string? returnUrl)
    {
        var normalized = Normalize(returnUrl);
        if (!normalized.StartsWith("/admin", StringComparison.Ordinal)
            || normalized.StartsWith("/admin/login", StringComparison.Ordinal)
            || normalized.StartsWith("/admin/signed-in", StringComparison.Ordinal))
        {
            return "/admin";
        }

        return normalized;
    }

    public static string AdminSignedInRedirect(string? returnUrl)
    {
        return "/admin/signed-in?returnUrl=" + Uri.EscapeDataString(NormalizeAdmin(returnUrl));
    }
}
