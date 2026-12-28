using Commons.EndPoints;
using Commons.Mediator;
using Identity.Application.Dto.Responses;
using Identity.Application.Queries;
using Identity.Application.Resources;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Identity.Api.Endpoints;

public sealed class GetCompanyUsersEndpoint : IEndpoint
{
  private static readonly CompanyUserDTO[] ResponseExample =
    [new CompanyUserDTO(CreateUserEndpoint.UserIdExample, "ana@empresa.mx", true, new RoleDTO(2, "Vendedor"))];

  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapGet("/users", HandleAsync)
      .RequireAuthorization()
      .WithTags(EndpointTags.Users)
      .WithName("GetCompanyUsers")
      .WithSummary(IdentityMessages.GetCompanyUsersSummary)
      .WithDescription(IdentityMessages.GetCompanyUsersDescription)
      .AddEndpointFilter<ValidationFilter<GetCompanyUsersQuery>>()
      .ProducesValidationProblem()
      .ProducesProblem(StatusCodes.Status401Unauthorized)
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithPaginationDocumentation()
      .WithRequiredIdentifier("company_id", "int64", 1)
      .WithResponseExample(StatusCodes.Status200OK, ResponseExample);

  private static async Task<Ok<IReadOnlyList<CompanyUserDTO>>> HandleAsync(
    [AsParameters] GetCompanyUsersQuery query, IMediator mediator, HttpResponse response,
    CancellationToken cancellationToken)
  {
    var page = await mediator.QueryAsync(query, cancellationToken).ConfigureAwait(false);
    response.WritePagination(query.Pagination, page.TotalCount);
    return TypedResults.Ok(page.Items);
  }
}
