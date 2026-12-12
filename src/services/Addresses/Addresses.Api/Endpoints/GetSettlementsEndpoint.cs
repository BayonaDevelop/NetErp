using Addresses.Application.Catalogs;
using Addresses.Application.Catalogs.GetSettlements;
using Addresses.Application.Resources;
using Commons.EndPoints;

namespace Addresses.Api.Endpoints;

public sealed class GetSettlementsEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPagedCatalog<GetSettlementsQuery, CatalogItemDTO>("/settlements")
      .WithName("GetSettlements")
      .WithSummary(AddressesMessages.GetSettlementsSummary)
      .WithDescription(AddressesMessages.GetSettlementsDescription)
      .WithRequiredIdentifier("locality_id", "int64", 35)
      .WithResponseExample(StatusCodes.Status200OK, (CatalogItemDTO[])[new CatalogItemDTO(1, "Americana")]);
}
