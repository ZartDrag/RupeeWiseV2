using Gateway.Auth;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Observability;

public sealed class ActiveSessionCollector : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly GatewayMetrics _metrics;
    private readonly ILogger<ActiveSessionCollector> _logger;

    public ActiveSessionCollector(
        IServiceScopeFactory scopes,
        GatewayMetrics metrics,
        ILogger<ActiveSessionCollector> logger)
    {
        _scopes = scopes;
        _metrics = metrics;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Refresh(stoppingToken);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task Refresh(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<GatewayDbContext>();
            var now = DateTimeOffset.UtcNow;
            var rows = await database.AuthTickets
                .AsNoTracking()
                .Where(ticket => ticket.ExpiresUtc > now)
                .GroupBy(ticket => ticket.Scheme)
                .Select(group => new { group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken);
            var users = rows.Where(row => row.Key == AuthSchemes.UserCookie).Sum(row => row.Count);
            var admins = rows.Where(row => row.Key == AuthSchemes.AdminCookie).Sum(row => row.Count);
            _metrics.SetActiveSessions(users, admins);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogDebug(exception, "Active session count was not updated");
        }
    }
}
