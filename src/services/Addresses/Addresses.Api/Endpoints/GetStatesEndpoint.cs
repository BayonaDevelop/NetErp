using Addresses.Application.Dto.Responses;
using Addresses.Application.Queries;
using Addresses.Application.Resources;
using Commons.EndPoints;

namespace Addresses.Api.Endpoints;

public sealed class GetStatesEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPagedCatalog<GetStatesQuery, StateDTO>("/states")
      .WithName("GetStates")
      .WithSummary(AddressesMessages.GetStatesSummary)
      .WithDescription(AddressesMessages.GetStatesDescription)
      .WithRequiredIdentifier("country_id", "int32", 1)
      .WithResponseExample(StatusCodes.Status200OK, (StateDTO[])[new StateDTO(14, "Jalisco", null)]);
}
