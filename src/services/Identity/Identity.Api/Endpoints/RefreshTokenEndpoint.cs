using Commons.EndPoints;
using Commons.Mediator;
using Identity.Application.Commands;
using Identity.Application.Dto.Requests;
using Identity.Application.Dto.Responses;
using Identity.Application.Resources;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Identity.Api.Endpoints;

public sealed class RefreshTokenEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPost("/refresh-token", HandleAsync)
      .WithTags(EndpointTags.Session)
      .WithName("RefreshToken")
      .WithSummary(IdentityMessages.RefreshTokenSummary)
      .WithDescription(IdentityMessages.RefreshTokenDescription)
      .ProducesValidationProblem()
      .ProducesProblem(StatusCodes.Status401Unauthorized)
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithRequestExample(new RefreshTokenDTO { RefreshToken = LoginEndpoint.TokensExample.RefreshToken })
      .WithResponseExample(StatusCodes.Status200OK, LoginEndpoint.TokensExample);

  private static async Task<Ok<TokensDTO>> HandleAsync(
    RefreshTokenDTO request, IMediator mediator, CancellationToken cancellationToken) =>
    TypedResults.Ok(
      await mediator.SendAsync(new RefreshTokenCommand(request), cancellationToken).ConfigureAwait(false));
}
