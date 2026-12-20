using System.Diagnostics;
using System.Text.RegularExpressions;
using Serilog.Context;

namespace Gateway.Middlewares;

public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CorrelationId";

    private static readonly Regex SafeId = new("^[A-Za-z0-9\\-_.]{1,64}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers[HeaderName].ToString();
        var correlationId = SafeId.IsMatch(supplied) ? supplied : Guid.NewGuid().ToString("n");
        context.TraceIdentifier = correlationId;
        context.Items[ItemKey] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        var activity = Activity.Current;
        activity?.SetTag("correlation.id", correlationId);
        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("TraceId", activity?.TraceId.ToString() ?? ""))
        using (LogContext.PushProperty("SpanId", activity?.SpanId.ToString() ?? ""))
        {
            await _next(context);
        }
    }
}
