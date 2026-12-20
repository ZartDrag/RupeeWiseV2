using Serilog.Core;
using Serilog.Events;

namespace Gateway.Observability;

public sealed class SecretRedactingEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        foreach (var property in logEvent.Properties)
        {
            if (!IsSensitive(property.Key) || IsFlag(property.Key, property.Value))
            {
                continue;
            }

            logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty(property.Key, "[redacted]"));
        }
    }

    private static bool IsSensitive(string name)
    {
        return name.Contains("token", StringComparison.OrdinalIgnoreCase)
            || name.Contains("secret", StringComparison.OrdinalIgnoreCase)
            || name.Contains("password", StringComparison.OrdinalIgnoreCase)
            || name.Contains("cookie", StringComparison.OrdinalIgnoreCase)
            || name.Contains("authorization", StringComparison.OrdinalIgnoreCase);
    }

    // Presence flags are booleans. Their names contain "token" or "cookie" and are not secrets.
    private static bool IsFlag(string name, LogEventPropertyValue value)
    {
        if (value is not ScalarValue { Value: bool })
        {
            return false;
        }

        return name.EndsWith("Present", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith("Attached", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith("Forwarded", StringComparison.OrdinalIgnoreCase);
    }
}
