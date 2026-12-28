using Commons.EndPoints;
using Commons.Mediator;
using Identity.Application.Dto.Responses;
using Identity.Application.Queries;
using Identity.Application.Resources;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Identity.Api.Endpoints;

public sealed class GetRolesEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapGet("/roles", HandleAsync)
      .RequireAuthorization()
      .WithTags(EndpointTags.Roles)
      .WithName("GetRoles")
      .WithSummary(IdentityMessages.GetRolesSummary)
      .WithDescription(IdentityMessages.GetRolesDescription)
      .ProducesProblem(StatusCodes.Status401Unauthorized)
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithResponseExample(StatusCodes.Status200OK, (RoleDTO[])[new RoleDTO(1, "Administrador"), new RoleDTO(2, "Vendedor")]);

  private static async Task<Ok<IReadOnlyList<RoleDTO>>> HandleAsync(IMediator mediator, CancellationToken cancellationToken) =>
    TypedResults.Ok(await mediator.QueryAsync(new GetRolesQuery(), cancellationToken).ConfigureAwait(false));
}
