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

  private static readonly string[] CompanyRoutes =
  [
    "POST /api/v1/company",
    "GET /api/v1/company/health",
    "GET /openapi/company/v1.json"
  ];

  /// <summary>
  /// Al ser la lista completa, también comprueba que las operaciones internas no se publican (SC-008 de la spec 003).
  /// </summary>
  [Test]
  public void OnlyRegistersTheRoutesOfTheContractsInTheirOwnApi()
  {
    var routes = ReadRoutes()
      .Select(route => $"{route.ClusterId} {string.Join(',', route.Match.Methods ?? [])} {route.Match.Path}");

    Assert.That(routes, Is.EquivalentTo((string[])
    [
      .. AddressesRoutes.Select(route => $"addresses {route}"),
      .. IdentityRoutes.Select(route => $"identity {route}"),
      .. CompanyRoutes.Select(route => $"company {route}")
    ]));
  }

  private IReadOnlyList<RouteConfig> ReadRoutes() =>
    Factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig().Routes;
}
