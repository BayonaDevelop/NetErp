using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Company.Test.Integration.Broker;

/// <summary>
/// El Api completo, sin sustituir nada, conectado al bus con la librería indicada.
/// </summary>
internal sealed class BrokerApiFactory(BrokerSettings broker, string provider) : WebApplicationFactory<Program>
{
  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    builder.UseSetting("OTEL_EXPORTER_OTLP_TIMEOUT", "1");
    builder.UseSetting("ConnectionStrings:Company", SqlServerFixture.ConnectionString);
    foreach (var (key, value) in broker.ToConfiguration(provider))
    {
      builder.UseSetting(key, value);
    }
  }
}
