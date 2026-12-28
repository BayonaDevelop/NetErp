using Commons.EndPoints;
using Commons.Mediator;
using Company.Application.Commands;
using Company.Application.Dto.Requests;
using Company.Application.Dto.Responses;
using Company.Application.Resources;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Company.Api.Endpoints;

public sealed class RegisterCompanyEndpoint : IEndpoint
{
  private static readonly RegisterCompanyDTO RequestExample = new()
  {
    Rfc = "ABC010203AB1",
    LegalName = "Comercializadora ABC",
    CommercialName = "ABC",
    TaxRegime = "601",
    Address = new CompanyAddressDTO
    {
      ZipCode = "44160",
      ExternalNumber = "123",
      Street = new CompanyAddressStreetDTO
      {
        Name = "Av. Juárez",
        SettlementName = "Americana",
        SettlementTypeId = 1,
        LocalityId = 35
      }
    },
    User = new CompanyUserDTO { Email = "ana@empresa.mx", Password = "Secreta123" }
  };

  private static readonly CompanyRegisteredDTO ResponseExample =
    new(12, 7, Guid.Parse("0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70"));

  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPost(string.Empty, HandleAsync)
      .WithTags(EndpointTags.Companies)
      .WithName("RegisterCompany")
      .WithSummary(CompanyMessages.RegisterCompanySummary)
      .WithDescription(CompanyMessages.RegisterCompanyDescription)
      .AddEndpointFilter<ValidationFilter<RegisterCompanyDTO>>()
      .ProducesValidationProblem()
      .ProducesProblem(StatusCodes.Status500InternalServerError)
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithRequestExample(RequestExample)
      .WithResponseExample(StatusCodes.Status201Created, ResponseExample);

  private static async Task<Created<CompanyRegisteredDTO>> HandleAsync(
    RegisterCompanyDTO company, IMediator mediator, CancellationToken cancellationToken)
  {
    var registered = await mediator
      .SendAsync(new RegisterCompanyCommand(company), cancellationToken)
      .ConfigureAwait(false);
    return TypedResults.Created((string?)null, registered);
  }
}
