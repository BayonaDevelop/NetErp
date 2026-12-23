using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Test;

[TestFixture]
public sealed class RouteRegistrationTests : GatewayTestBase
{
  private static readonly string[] AddressesRoutes =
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
    "GET /openapi/addresses/v1.json"
  ];

  private static readonly string[] IdentityRoutes =
  [
    "POST /api/v1/identity/users",
    "GET /api/v1/identity/users",
    "GET /api/v1/identity/users/{id}",
    "POST /api/v1/identity/login",
    "POST /api/v1/identity/refresh-token",
    "POST /api/v1/identity/logout",
    "GET /api/v1/identity/roles",
    "GET /api/v1/identity/health",
    "GET /openapi/identity/v1.json"
  ];

  [Test]
  public void OnlyRegistersTheRoutesOfTheContracts() =>
    Assert.That(ReadRoutes().Select(Describe), Is.EquivalentTo((string[])[.. AddressesRoutes, .. IdentityRoutes]));

  [Test]
  public void EveryRouteGoesToItsOwnApi()
  {
    Assert.Multiple(() =>
    {
      Assert.That(ReadRoutesOf("addresses"), Is.EquivalentTo(AddressesRoutes));
      Assert.That(ReadRoutesOf("identity"), Is.EquivalentTo(IdentityRoutes));
    });
  }

  [Test]
  public void NoRouteUsesAWildcard() =>
    Assert.That(ReadRoutes().Select(route => route.Match.Path), Has.None.Contains("*"));

  private IEnumerable<string> ReadRoutesOf(string cluster) =>
    ReadRoutes()
      .Where(route => string.Compare(route.ClusterId, cluster, StringComparison.Ordinal) == 0)
      .Select(Describe);

  private IReadOnlyList<RouteConfig> ReadRoutes() =>
    Factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig().Routes;

  private static string Describe(RouteConfig route) =>
    $"{string.Join(',', route.Match.Methods ?? [])} {route.Match.Path}";
}
