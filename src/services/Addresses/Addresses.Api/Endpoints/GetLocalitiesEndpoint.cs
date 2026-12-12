using Addresses.Application.Catalogs;
using Addresses.Application.Catalogs.GetLocalities;
using Addresses.Application.Resources;
using Commons.EndPoints;

namespace Addresses.Api.Endpoints;

public sealed class GetLocalitiesEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPagedCatalog<GetLocalitiesQuery, CatalogItemDTO>("/localities")
      .WithName("GetLocalities")
      .WithSummary(AddressesMessages.GetLocalitiesSummary)
      .WithDescription(AddressesMessages.GetLocalitiesDescription)
      .WithRequiredIdentifier("municipality_id", "int64", 120)
      .WithResponseExample(StatusCodes.Status200OK, (CatalogItemDTO[])[new CatalogItemDTO(35, "Centro")]);
}
