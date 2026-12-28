using Addresses.Application.Commands;
using Addresses.Application.Dto.Requests;
using Addresses.Application.Dto.Responses;
using Addresses.Application.Resources;
using Commons.EndPoints;
using Commons.Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Addresses.Api.Endpoints;

public sealed class CreateAddressEndpoint : IEndpoint
{
  private static readonly AddressIdDTO ResponseExample = new(7);

  private static readonly CreateAddressDTO RequestExample = new()
  {
    ZipCode = "44160",
    InternalNumber = "4B",
    ExternalNumber = "123",
    Indications = "Portón negro",
    Street = new AddressStreetDTO
    {
      Name = "Av. Juárez",
      SettlementName = "Americana",
      SettlementTypeId = 1,
      LocalityId = 35
    }
  };

  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPost(string.Empty, HandleAsync)
      .WithTags(EndpointTags.Addresses)
      .WithName("CreateAddress")
      .WithSummary(AddressesMessages.CreateAddressSummary)
      .WithDescription(AddressesMessages.CreateAddressDescription)
      .AddEndpointFilter<ValidationFilter<CreateAddressDTO>>()
      .ProducesValidationProblem()
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithRequestExample(RequestExample)
      .WithResponseExample(StatusCodes.Status200OK, ResponseExample)
      .WithResponseExample(StatusCodes.Status201Created, ResponseExample);

  private static async Task<Results<Created<AddressIdDTO>, Ok<AddressIdDTO>>> HandleAsync(
    CreateAddressDTO address, IMediator mediator, HttpRequest request, CancellationToken cancellationToken)
  {
    var result = await mediator
      .SendAsync(new CreateAddressCommand(address), cancellationToken)
      .ConfigureAwait(false);
    var body = new AddressIdDTO(result.Id);
    return result.IsNew
      ? TypedResults.Created($"{request.Path}/{result.Id}", body)
      : TypedResults.Ok(body);
  }
}
