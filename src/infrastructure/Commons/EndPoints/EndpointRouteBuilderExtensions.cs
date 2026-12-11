using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Commons.EndPoints;

public static class EndpointRouteBuilderExtensions
{
  public static IEndpointRouteBuilder MapEndpoints(
    this IEndpointRouteBuilder routes, string specName, Assembly assembly)
  {
    var group = routes.MapGroup($"/api/v1/{specName.ToLowerInvariant()}");
    var endpointTypes = assembly
      .GetTypes()
      .Where(type => type is { IsAbstract: false, IsInterface: false } && type.IsAssignableTo(typeof(IEndpoint)));
    foreach (var endpointType in endpointTypes)
    {
      var endpoint = (IEndpoint)Activator.CreateInstance(endpointType)!;
      endpoint.Map(group);
    }

    return routes;
  }
}
