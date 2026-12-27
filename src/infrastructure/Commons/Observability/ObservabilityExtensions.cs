using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Sinks.OpenTelemetry;

namespace Commons.Observability;

public static class ObservabilityExtensions
{
  /// <summary>
  /// Variable estándar de OpenTelemetry. Sus exportadores ya la leen; el de Serilog no.
  /// </summary>
  private const string OtlpTimeoutVariable = "OTEL_EXPORTER_OTLP_TIMEOUT";
  private const int DefaultOtlpTimeoutInMilliseconds = 10_000;

  private static readonly string[] MessagingSources = ["Wolverine", "MassTransit"];

  public static IHostApplicationBuilder AddObservability(this IHostApplicationBuilder builder, string serviceName)
  {
    var settings = builder.Configuration.GetSection(ObservabilitySettings.SectionName).Get<ObservabilitySettings>()
      ?? new ObservabilitySettings();
    var endpoint = new Uri(settings.OtlpEndpoint);

    // Serilog aplica los niveles mínimos; los demás proveedores no deben filtrar antes que él.
    builder.Logging
      .ClearProviders()
      .SetMinimumLevel(LogLevel.Trace)
      .AddSerilog(CreateLogger(builder.Configuration, settings, serviceName), dispose: true);

    builder.Services
      .AddOpenTelemetry()
      .ConfigureResource(resource => resource.AddService(serviceName, serviceVersion: settings.ServiceVersion))
      .WithTracing(tracing => tracing
        .RecordEverythingInDevelopment(builder.Environment)
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSqlClientInstrumentation()
        .AddSource(MessagingSources)
        .AddOtlpExporter(options => Configure(options, endpoint)))
      .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSqlClientInstrumentation()
        .AddOtlpExporter(options => Configure(options, endpoint)));

    return builder;
  }

  /// <summary>
  /// Sin esto, una petición que llega marcada como no muestreada no deja traza.
  /// </summary>
  private static TracerProviderBuilder RecordEverythingInDevelopment(
    this TracerProviderBuilder tracing, IHostEnvironment environment) =>
    environment.IsDevelopment() ? tracing.SetSampler(new AlwaysOnSampler()) : tracing;

  private static Serilog.ILogger CreateLogger(
    IConfiguration configuration, ObservabilitySettings settings, string serviceName) =>
    new LoggerConfiguration()
      .ReadFrom.Configuration(configuration)
      .Enrich.FromLogContext()
      .WriteTo.Console()
      .WriteTo.OpenTelemetry(options =>
      {
        options.Endpoint = settings.OtlpEndpoint;
        options.Protocol = OtlpProtocol.Grpc;
        options.ResourceAttributes = new Dictionary<string, object>
        {
          ["service.name"] = serviceName,
          ["service.version"] = settings.ServiceVersion
        };
        options.OnBeginSuppressInstrumentation = SuppressInstrumentationScope.Begin;
        options.HttpMessageHandler = new SocketsHttpHandler
        {
          ActivityHeadersPropagator = null,
          ConnectTimeout = TimeSpan.FromMilliseconds(
            configuration.GetValue(OtlpTimeoutVariable, DefaultOtlpTimeoutInMilliseconds))
        };
      })
      .CreateLogger();

  private static void Configure(OtlpExporterOptions options, Uri endpoint)
  {
    options.Protocol = OtlpExportProtocol.Grpc;
    options.Endpoint = endpoint;
  }
}
