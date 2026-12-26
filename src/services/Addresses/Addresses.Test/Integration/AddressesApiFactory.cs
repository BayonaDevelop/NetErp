using Commons.Messaging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Addresses.Test.Integration;

public sealed class AddressesApiFactory(string? connectionString) : WebApplicationFactory<Program>
{
  public const string UnreachableConnectionString =
    "Data Source=127.0.0.1,1;Initial Catalog=none;User ID=none;Password=none;Connect Timeout=1;Encrypt=False";

  private const string BusConnectionString =
    "Endpoint=sb://localhost;SharedAccessKeyName=test;SharedAccessKey=dGVzdA==;UseDevelopmentEmulator=true;";

  /// <summary>
  /// En las pruebas no hay colector de telemetría: sin este límite, cada Api tarda unos 8 segundos en cerrarse.
  /// </summary>
  private const string TelemetryTimeoutInMilliseconds = "1";

  public AddressesApiFactory() : this(SqlServerFixture.ConnectionString)
  {
  }

  public CapturingMessageSender Sender { get; } = new();

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    builder.UseSetting("OTEL_EXPORTER_OTLP_TIMEOUT", TelemetryTimeoutInMilliseconds);
    builder.UseSetting("Messaging:Provider", "Wolverine");
    builder.UseSetting("AzureServiceBus:ConnectionString", BusConnectionString);
    builder.ConfigureTestServices(services => services
      .RemoveBusConnection()
      .Replace(ServiceDescriptor.Singleton<IMessageSender>(Sender)));
    if (connectionString is not null)
    {
      builder.UseSetting("ConnectionStrings:Addresses", connectionString);
    }
  }
}
