using Addresses.Application.Catalogs;
using Addresses.Application.Catalogs.GetMunicipalities;
using Addresses.Application.Resources;
using Commons.EndPoints;

namespace Addresses.Api.Endpoints;

public sealed class GetMunicipalitiesEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPagedCatalog<GetMunicipalitiesQuery, CatalogItemDTO>("/municipalities")
      .WithName("GetMunicipalities")
      .WithSummary(AddressesMessages.GetMunicipalitiesSummary)
      .WithDescription(AddressesMessages.GetMunicipalitiesDescription)
      .WithRequiredIdentifier("state_id", "int64", 14)
      .WithResponseExample(StatusCodes.Status200OK, (CatalogItemDTO[])[new CatalogItemDTO(120, "Guadalajara")]);
}
