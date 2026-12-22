using System.Diagnostics;
using Gateway.Middlewares;

namespace Gateway.Observability;

public static class TracePropagation
{
    public const string TraceParent = "traceparent";
    public const string TraceState = "tracestate";

    public static void Apply(HttpRequestMessage request, HttpContext context)
    {
        if (context.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var correlation)
            && correlation is string correlationId
            && correlationId.Length > 0)
        {
            request.Headers.Remove(CorrelationIdMiddleware.HeaderName);
            request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, correlationId);
        }

        var activity = Activity.Current;
        if (activity is null)
        {
            return;
        }

        var parent = activity.Id;
        if (string.IsNullOrEmpty(parent))
        {
            return;
        }

        request.Headers.Remove(TraceParent);
        request.Headers.TryAddWithoutValidation(TraceParent, parent);
        if (!string.IsNullOrEmpty(activity.TraceStateString))
        {
            request.Headers.Remove(TraceState);
            request.Headers.TryAddWithoutValidation(TraceState, activity.TraceStateString);
        }
    }
}
