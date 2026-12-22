using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Gateway.Observability;

public sealed class GatewayMetrics : IDisposable
{
    public const string MeterName = "RupeeWise.Gateway";

    private readonly Meter _meter = new(MeterName);
    private readonly Counter<long> _tokenEndpoint;
    private readonly Counter<long> _adminActions;
    private readonly Counter<long> _entitlementChanges;
    private int _userSessions;
    private int _adminSessions;

    public GatewayMetrics()
    {
        _tokenEndpoint = _meter.CreateCounter<long>("rupeewise.token_refresh");
        _adminActions = _meter.CreateCounter<long>("rupeewise.admin.actions");
        _entitlementChanges = _meter.CreateCounter<long>("rupeewise.entitlements.changes");
        _meter.CreateObservableGauge("rupeewise.sessions.active", ObserveSessions);
    }

    public void RecordTokenEndpoint(string grant, bool success)
    {
        _tokenEndpoint.Add(
            1,
            new KeyValuePair<string, object?>("result", success ? "success" : "failure"),
            new KeyValuePair<string, object?>("grant", grant));
    }

    public void RecordAdminAction(string action)
    {
        _adminActions.Add(1, new KeyValuePair<string, object?>("action", action));
        if (string.Equals(action, "Grant", StringComparison.Ordinal)
            || string.Equals(action, "Revoke", StringComparison.Ordinal))
        {
            _entitlementChanges.Add(1, new KeyValuePair<string, object?>("action", action.ToLowerInvariant()));
        }
    }

    public void SetActiveSessions(int userSessions, int adminSessions)
    {
        Volatile.Write(ref _userSessions, userSessions);
        Volatile.Write(ref _adminSessions, adminSessions);
    }

    public void Dispose()
    {
        _meter.Dispose();
    }

    private IEnumerable<Measurement<int>> ObserveSessions()
    {
        yield return new Measurement<int>(Volatile.Read(ref _userSessions), new KeyValuePair<string, object?>("scheme", "user"));
        yield return new Measurement<int>(Volatile.Read(ref _adminSessions), new KeyValuePair<string, object?>("scheme", "admin"));
    }
}
