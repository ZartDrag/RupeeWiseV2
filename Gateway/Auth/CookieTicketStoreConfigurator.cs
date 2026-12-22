using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;

namespace Gateway.Auth;

public sealed class CookieTicketStoreConfigurator : IPostConfigureOptions<CookieAuthenticationOptions>
{
    private readonly ITicketStore _ticketStore;

    public CookieTicketStoreConfigurator(ITicketStore ticketStore)
    {
        _ticketStore = ticketStore;
    }

    public void PostConfigure(string? name, CookieAuthenticationOptions options)
    {
        if (string.Equals(name, AuthSchemes.UserCookie, StringComparison.Ordinal)
            || string.Equals(name, AuthSchemes.AdminCookie, StringComparison.Ordinal))
        {
            options.SessionStore = _ticketStore;
        }
    }
}
