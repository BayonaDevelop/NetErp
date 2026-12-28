using System.ComponentModel;
using Addresses.Application.Dto.Responses;
using Addresses.Application.Queries;
using Addresses.Application.Resources;
using Commons.EndPoints;
using Commons.Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Addresses.Api.Endpoints;

public sealed class GetAddressByIdEndpoint : IEndpoint
{
  private static readonly AddressDTO ResponseExample = new()
  {
    Id = 7,
    CountryId = 1,
    StateId = 14,
    MunicipalityId = 120,
    LocalityId = 35,
    SettlementId = 1,
    SettlementName = "Americana",
    SettlementTypeId = 1,
    SettlementTypeName = "Colonia",
    StreetId = 1,
    StreetName = "Av. Juárez",
    StreetAId = null,
    StreetAName = null,
    StreetBId = null,
    StreetBName = null,
    ZipCode = "44160",
    InternalNumber = "4B",
    ExternalNumber = "123",
    Indications = "Portón negro"
  };

  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapGet("/{id}", HandleAsync)
      .WithTags(EndpointTags.Addresses)
      .WithName("GetAddressById")
      .WithSummary(AddressesMessages.GetAddressByIdSummary)
      .WithDescription(AddressesMessages.GetAddressByIdDescription)
      .ProducesValidationProblem()
      .ProducesProblem(StatusCodes.Status404NotFound)
      .ProducesProblem(StatusCodes.Status500InternalServerError)
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithResponseExample(StatusCodes.Status200OK, ResponseExample);

  private static async Task<Ok<AddressDTO>> HandleAsync(
    [Description(AddressesMessages.AddressIdDescription)] long id,
    IMediator mediator,
    CancellationToken cancellationToken) =>
    TypedResults.Ok(
      await mediator.QueryAsync(new GetAddressByIdQuery(id), cancellationToken).ConfigureAwait(false));
}
