using Addresses.Application.Dto.Responses;
using Addresses.Application.Queries;
using Addresses.Application.Resources;
using Commons.EndPoints;

namespace Addresses.Api.Endpoints;

public sealed class GetCountriesEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPagedCatalog<GetCountriesQuery, CountryDTO>("/countries")
      .WithName("GetCountries")
      .WithSummary(AddressesMessages.GetCountriesSummary)
      .WithDescription(AddressesMessages.GetCountriesDescription)
      .WithResponseExample(StatusCodes.Status200OK, (CountryDTO[])[new CountryDTO(1, "México", null)]);
}
