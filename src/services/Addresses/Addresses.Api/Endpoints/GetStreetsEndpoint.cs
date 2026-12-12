using Addresses.Application.Catalogs;
using Addresses.Application.Catalogs.GetStreets;
using Addresses.Application.Resources;
using Commons.EndPoints;

namespace Addresses.Api.Endpoints;

public sealed class GetStreetsEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPagedCatalog<GetStreetsQuery, CatalogItemDTO>("/streets")
      .WithName("GetStreets")
      .WithSummary(AddressesMessages.GetStreetsSummary)
      .WithDescription(AddressesMessages.GetStreetsDescription)
      .WithRequiredIdentifier("settlement_id", "int64", 1)
      .WithResponseExample(StatusCodes.Status200OK, (CatalogItemDTO[])[new CatalogItemDTO(1, "Av. Juárez")]);
}
