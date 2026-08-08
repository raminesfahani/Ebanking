using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

namespace Ebanking.BuildingBlocks.Observability;

public static class ObservabilityExtensions
{
    public static WebApplicationBuilder AddEbankingObservability(this WebApplicationBuilder builder, string serviceName)
    {
        builder.Host.UseSerilog((ctx, cfg) =>
            cfg.ReadFrom.Configuration(ctx.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Service", serviceName)
                .WriteTo.Console());

        var disableOtel = builder.Configuration.GetValue("Ebanking:DisableOpenTelemetry", false)
            || string.Equals(Environment.GetEnvironmentVariable("EBANKING_DISABLE_OTEL"), "true", StringComparison.OrdinalIgnoreCase);

        if (!disableOtel)
        {
            builder.Services.AddOpenTelemetry()
                .ConfigureResource(r => r.AddService(serviceName))
                .WithTracing(t => t
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddOtlpExporter())
                .WithMetrics(m => m
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddOtlpExporter());
        }

        builder.Services.AddHealthChecks();
        return builder;
    }

    public static WebApplication UseEbankingObservability(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        app.MapHealthChecks("/health");
        return app;
    }
}
