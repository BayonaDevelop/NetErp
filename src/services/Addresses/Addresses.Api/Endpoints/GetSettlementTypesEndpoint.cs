using Addresses.Application.Catalogs;
using Addresses.Application.Catalogs.GetSettlementTypes;
using Addresses.Application.Resources;
using Commons.EndPoints;
using Commons.Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Addresses.Api.Endpoints;

public sealed class GetSettlementTypesEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapGet("/settlement-types", HandleAsync)
      .WithTags(EndpointTags.Catalogs)
      .WithName("GetSettlementTypes")
      .WithSummary(AddressesMessages.GetSettlementTypesSummary)
      .WithDescription(AddressesMessages.GetSettlementTypesDescription)
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithResponseExample(StatusCodes.Status200OK, (CatalogItemDTO[])[new CatalogItemDTO(1, "Colonia")]);

  private static async Task<Ok<IReadOnlyList<CatalogItemDTO>>> HandleAsync(
    [AsParameters] GetSettlementTypesQuery query, IMediator mediator, CancellationToken cancellationToken) =>
    TypedResults.Ok(await mediator.QueryAsync(query, cancellationToken).ConfigureAwait(false));
}
