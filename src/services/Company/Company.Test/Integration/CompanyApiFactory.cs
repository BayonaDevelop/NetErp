using Company.Application.Saga;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Saga.Messaging;
using Saga.Orchestration;
using Wolverine;

namespace Company.Test.Integration;

/// <summary>
/// El Api completo, con la librería de mensajería indicada registrada pero sin conectarse al bus.
/// </summary>
public sealed class CompanyApiFactory(string? connectionString, string? provider, string? busConnectionString)
  : WebApplicationFactory<Program>
{
  public const string Wolverine = "Wolverine";
  public const string MassTransit = "MassTransit";

  public const string UnreachableConnectionString =
    "Data Source=127.0.0.1,1;Initial Catalog=none;User ID=none;Password=none;Connect Timeout=1;Encrypt=False";

  public const string BusConnectionString =
    "Endpoint=sb://localhost;SharedAccessKeyName=test;SharedAccessKey=dGVzdA==;UseDevelopmentEmulator=true;";

  /// <summary>
  /// En las pruebas no hay colector de telemetría: sin este límite, cada Api tarda unos 8 segundos en cerrarse.
  /// </summary>
  private const string TelemetryTimeoutInMilliseconds = "1";

  public CompanyApiFactory() : this(Wolverine)
  {
  }

  public CompanyApiFactory(string provider) : this(SqlServerFixture.ConnectionString, provider, BusConnectionString)
  {
  }

  /// <summary>
  /// Usa el outbox de la librería indicada en lugar del doble. Los mensajes se guardan, pero no salen al bus.
  /// </summary>
  public bool UsesRealOutbox { get; init; }

  public MutableTimeProvider Clock { get; } = new();

  public FakeBus Bus => Services.GetRequiredService<FakeBus>();

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    builder.UseSetting("OTEL_EXPORTER_OTLP_TIMEOUT", TelemetryTimeoutInMilliseconds);
    UseOptionalSetting(builder, "ConnectionStrings:Company", connectionString);
    UseOptionalSetting(builder, "Messaging:Provider", provider);
    UseOptionalSetting(builder, "AzureServiceBus:ConnectionString", busConnectionString);
    builder.ConfigureTestServices(services =>
    {
      if (UsesRealOutbox && string.Compare(provider, Wolverine, StringComparison.Ordinal) == 0)
      {
        services.DisableAllExternalWolverineTransports();
      }
      else
      {
        services.RemoveBusConnection();
      }

      if (!UsesRealOutbox)
      {
        services.Replace(ServiceDescriptor.Scoped<IMessageOutbox, FakeMessageOutbox>());
      }

      services.Remove(services.Single(service =>
        service.ImplementationType == typeof(SagaRecoveryService<CompanyRegistrationSaga>)));
      services.AddSingleton<TimeProvider>(Clock);
      services.AddSingleton<FakeBus>();
      services.Replace(ServiceDescriptor.Scoped<IMessageSender, FakeMessageSender>());
      services.AddSingleton(new RegistrationTimeouts
      {
        Request = TimeSpan.FromSeconds(2),
        UserValidation = TimeSpan.FromSeconds(1),
        PollingInterval = TimeSpan.FromMilliseconds(10)
      });
    });
  }

  private static void UseOptionalSetting(IWebHostBuilder builder, string key, string? value)
  {
    if (value is not null)
    {
      builder.UseSetting(key, value);
    }
  }
}
