using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Commons.Observability;

public static class ObservabilityExtensions
{
  private static readonly string[] MessagingSources = ["Wolverine", "MassTransit"];

  public static IHostApplicationBuilder AddObservability(this IHostApplicationBuilder builder, string serviceName)
  {
    var settings = builder.Configuration.GetSection(ObservabilitySettings.SectionName).Get<ObservabilitySettings>()
      ?? new ObservabilitySettings();

    builder.Services
      .AddOpenTelemetry()
      .ConfigureResource(resource => resource.AddService(serviceName, serviceVersion: settings.ServiceVersion))
      .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSqlClientInstrumentation()
        .AddSource(MessagingSources))
      .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSqlClientInstrumentation())
      .WithLogging()
      .UseOtlpExporter(OtlpExportProtocol.Grpc, new Uri(settings.OtlpEndpoint));

    return builder;
  }
}
