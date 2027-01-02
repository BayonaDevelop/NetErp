using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Gateway.Test;

/// <summary>
/// Levanta el Gateway con un servicio de prueba en lugar de los Api de Addresses, Identity y Company.
/// </summary>
public abstract class GatewayTestBase
{
  /// <summary>
  /// En las pruebas no hay colector de telemetría: sin este límite, el Gateway tarda unos 8 segundos en cerrarse.
  /// </summary>
  private const string TelemetryTimeoutInMilliseconds = "1";

  private ApiStub _api = null!;

  protected WebApplicationFactory<Program> Factory { get; private set; } = null!;

  protected HttpClient Client { get; private set; } = null!;

  [OneTimeSetUp]
  public async Task StartGatewayAsync()
  {
    _api = await ApiStub.StartAsync(CancellationToken.None).ConfigureAwait(false);
    Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
      builder.UseEnvironment("Testing");
      builder.UseSetting("OTEL_EXPORTER_OTLP_TIMEOUT", TelemetryTimeoutInMilliseconds);
      builder.UseSetting("ALLOWED_ORIGINS", "http://localhost:4000/;https://shop.example.com");
      builder.UseSetting("ReverseProxy:Clusters:addresses:Destinations:api:Address", _api.Address);
      builder.UseSetting("ReverseProxy:Clusters:identity:Destinations:api:Address", _api.Address);
      builder.UseSetting("ReverseProxy:Clusters:company:Destinations:api:Address", _api.Address);
    });
    Client = Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
  }

  [OneTimeTearDown]
  public async Task StopGatewayAsync()
  {
    Client.Dispose();
    await Factory.DisposeAsync().ConfigureAwait(false);
    await _api.DisposeAsync().ConfigureAwait(false);
  }
}
