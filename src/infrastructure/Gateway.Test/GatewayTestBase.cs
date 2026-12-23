using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Gateway.Test;

/// <summary>
/// Levanta el Gateway con un servicio de prueba en lugar de los Api de Addresses e Identity.
/// </summary>
public abstract class GatewayTestBase
{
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
      builder.UseSetting("ReverseProxy:Clusters:addresses:Destinations:api:Address", _api.Address);
      builder.UseSetting("ReverseProxy:Clusters:identity:Destinations:api:Address", _api.Address);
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
