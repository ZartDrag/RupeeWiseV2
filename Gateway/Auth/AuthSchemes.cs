namespace Gateway.Auth;

public static class AuthSchemes
{
    public const string UserCookie = "User.Cookie";
    public const string UserOidc = "User.Oidc";
    public const string AdminCookie = "Admin.Cookie";
    public const string AdminOidc = "Admin.Oidc";
}

public static class AuthTicketProtection
{
    public const string Purpose = "Gateway.AuthTickets.v1";
}
