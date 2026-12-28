using System.ComponentModel;
using Commons.EndPoints;
using Commons.Mediator;
using Identity.Application.Dto.Responses;
using Identity.Application.Queries;
using Identity.Application.Resources;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Identity.Api.Endpoints;

public sealed class GetUserEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapGet("/users/{id}", HandleAsync)
      .RequireAuthorization()
      .WithTags(EndpointTags.Users)
      .WithName("GetUser")
      .WithSummary(IdentityMessages.GetUserSummary)
      .WithDescription(IdentityMessages.GetUserDescription)
      .ProducesValidationProblem()
      .ProducesProblem(StatusCodes.Status401Unauthorized)
      .ProducesProblem(StatusCodes.Status404NotFound)
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithResponseExample(StatusCodes.Status200OK, new UserDTO(CreateUserEndpoint.UserIdExample, "ana@empresa.mx", true));

  private static async Task<Ok<UserDTO>> HandleAsync(
    [Description(IdentityMessages.UserIdDescription)] Guid id, IMediator mediator, CancellationToken cancellationToken) =>
    TypedResults.Ok(await mediator.QueryAsync(new GetUserQuery(id), cancellationToken).ConfigureAwait(false));
}
