using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Addresses.Test.Integration;

public sealed class AddressesApiFactory(string? connectionString) : WebApplicationFactory<Program>
{
  public const string UnreachableConnectionString =
    "Data Source=127.0.0.1,1;Initial Catalog=none;User ID=none;Password=none;Connect Timeout=1;Encrypt=False";

  /// <summary>
  /// En las pruebas no hay colector de telemetría: sin este límite, cada Api tarda unos 8 segundos en cerrarse.
  /// </summary>
  private const string TelemetryTimeoutInMilliseconds = "1";

  public AddressesApiFactory() : this(SqlServerFixture.ConnectionString)
  {
  }

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    builder.UseSetting("OTEL_EXPORTER_OTLP_TIMEOUT", TelemetryTimeoutInMilliseconds);
    if (connectionString is not null)
    {
      builder.UseSetting("ConnectionStrings:Addresses", connectionString);
    }
  }
}
