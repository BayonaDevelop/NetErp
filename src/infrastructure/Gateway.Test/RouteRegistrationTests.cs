using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Test;

[TestFixture]
public sealed class RouteRegistrationTests
{
  private WebApplicationFactory<Program> _factory = null!;

  [OneTimeSetUp]
  public void Start()
  {
    _factory = new WebApplicationFactory<Program>()
      .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
  }

  [OneTimeTearDown]
  public async Task StopAsync()
  {
    await _factory.DisposeAsync().ConfigureAwait(false);
  }

  [Test]
  public void RegistersOneRoutePerEndpoint()
  {
    var routes = _factory.Services
      .GetRequiredService<IProxyConfigProvider>()
      .GetConfig()
      .Routes
      .Select(route => $"{string.Join(',', route.Match.Methods ?? [])} {route.Match.Path}");

    Assert.That(routes, Is.EquivalentTo(
    [
      "GET /api/v1/addresses/countries",
      "GET /api/v1/addresses/states",
      "GET /api/v1/addresses/municipalities",
      "GET /api/v1/addresses/localities",
      "GET /api/v1/addresses/settlement-types",
      "GET /api/v1/addresses/settlements",
      "GET /api/v1/addresses/streets",
      "POST /api/v1/addresses",
      "GET /api/v1/addresses/{id}",
      "GET /api/v1/addresses/health",
      "GET /openapi/addresses/v1.json",
      "POST /api/v1/identity/users",
      "GET /api/v1/identity/users",
      "GET /api/v1/identity/users/{id}",
      "POST /api/v1/identity/login",
      "POST /api/v1/identity/refresh-token",
      "POST /api/v1/identity/logout",
      "GET /api/v1/identity/roles",
      "GET /api/v1/identity/health",
      "GET /openapi/identity/v1.json"
    ]));
  }
}
