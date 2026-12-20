using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Auth;

public sealed class PostgresTicketStore : ITicketStore
{
    private static readonly TimeSpan FallbackLifetime = TimeSpan.FromMinutes(30);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IDataProtector _protector;

    public PostgresTicketStore(IServiceScopeFactory scopeFactory, IDataProtectionProvider dataProtection)
    {
        _scopeFactory = scopeFactory;
        _protector = dataProtection.CreateProtector(AuthTicketProtection.Purpose);
    }

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = Guid.NewGuid().ToString("N");
        var record = ToRecord(key, ticket);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GatewayDbContext>();
        db.AuthTickets.Add(record);
        await db.SaveChangesAsync();
        return key;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GatewayDbContext>();
        var record = await db.AuthTickets.FirstOrDefaultAsync(item => item.Key == key);
        if (record is null)
        {
            db.AuthTickets.Add(ToRecord(key, ticket));
        }
        else
        {
            Copy(record, ticket);
        }

        await db.SaveChangesAsync();
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GatewayDbContext>();
        var record = await db.AuthTickets.FirstOrDefaultAsync(item => item.Key == key);
        if (record is null)
        {
            return null;
        }

        if (record.ExpiresUtc <= DateTimeOffset.UtcNow)
        {
            db.AuthTickets.Remove(record);
            await db.SaveChangesAsync();
            return null;
        }

        try
        {
            var bytes = _protector.Unprotect(record.Value);
            return TicketSerializer.Default.Deserialize(bytes);
        }
        catch (CryptographicException)
        {
            db.AuthTickets.Remove(record);
            await db.SaveChangesAsync();
            return null;
        }
    }

    public async Task RemoveAsync(string key)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GatewayDbContext>();
        await db.AuthTickets.Where(item => item.Key == key).ExecuteDeleteAsync();
    }

    private AuthTicket ToRecord(string key, AuthenticationTicket ticket)
    {
        var record = new AuthTicket { Key = key };
        Copy(record, ticket);
        return record;
    }

    private void Copy(AuthTicket record, AuthenticationTicket ticket)
    {
        record.Scheme = string.IsNullOrEmpty(ticket.AuthenticationScheme)
            ? AuthSchemes.UserCookie
            : ticket.AuthenticationScheme;
        var subject = ticket.Principal.FindFirst("sub")?.Value;
        record.UserId = Guid.TryParse(subject, out var userId) ? userId : null;
        record.Value = _protector.Protect(TicketSerializer.Default.Serialize(ticket));
        record.ExpiresUtc = ticket.Properties.ExpiresUtc ?? DateTimeOffset.UtcNow.Add(FallbackLifetime);
    }
}
