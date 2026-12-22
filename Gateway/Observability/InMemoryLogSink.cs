using System.Collections.Concurrent;
using Serilog.Core;
using Serilog.Events;

namespace Gateway.Observability;

public sealed class InMemoryLogSink : ILogEventSink
{
    public static InMemoryLogSink? Capture { get; set; }

    public ConcurrentQueue<LogEvent> Events { get; } = new();

    public void Emit(LogEvent logEvent)
    {
        Events.Enqueue(logEvent);
    }
}
