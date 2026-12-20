using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Gateway.Observability;

public static class Telemetry
{
    public static IServiceCollection AddRupeeWiseTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        string fallbackServiceName,
        string? meterName = null)
    {
        var serviceName = configuration["OTEL_SERVICE_NAME"];
        if (string.IsNullOrWhiteSpace(serviceName))
        {
            serviceName = configuration["Observability:ServiceName"];
        }

        if (string.IsNullOrWhiteSpace(serviceName))
        {
            serviceName = fallbackServiceName;
        }

        var otlp = configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
        var prometheus = configuration.GetValue("Observability:Prometheus:Enabled", false);
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation();
                if (!string.IsNullOrWhiteSpace(otlp))
                {
                    tracing.AddOtlpExporter();
                }
            })
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation();
                if (!string.IsNullOrWhiteSpace(meterName))
                {
                    metrics.AddMeter(meterName);
                }

                if (!string.IsNullOrWhiteSpace(otlp))
                {
                    metrics.AddOtlpExporter();
                }

                if (prometheus)
                {
                    metrics.AddPrometheusExporter();
                }
            });
        return services;
    }

    public static void MapRupeeWiseMetrics(this WebApplication app)
    {
        if (app.Configuration.GetValue("Observability:Prometheus:Enabled", false))
        {
            app.MapPrometheusScrapingEndpoint("/metrics").AllowAnonymous();
            return;
        }

        // The shell fallback would otherwise answer /metrics with the product page.
        app.MapGet("/metrics", () => Results.NotFound()).AllowAnonymous();
    }
}
