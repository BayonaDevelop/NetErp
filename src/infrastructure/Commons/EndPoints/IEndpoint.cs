using Microsoft.AspNetCore.Routing;

namespace Commons.EndPoints;

public interface IEndpoint
{
  void Map(IEndpointRouteBuilder routes);
}
