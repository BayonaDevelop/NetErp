using System.Security.Claims;
using Commons.EndPoints;
using Commons.Mediator;
using Identity.Api.Authentication;
using Identity.Application.Commands;
using Identity.Application.Resources;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Identity.Api.Endpoints;

public sealed class LogoutEndpoint : IEndpoint
{
  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPost("/logout", HandleAsync)
      .RequireAuthorization()
      .WithTags(EndpointTags.Session)
      .WithName("Logout")
      .WithSummary(IdentityMessages.LogoutSummary)
      .WithDescription(IdentityMessages.LogoutDescription)
      .ProducesProblem(StatusCodes.Status401Unauthorized)
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

  private static async Task<NoContent> HandleAsync(
    ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
  {
    SessionClaims.TryGetUserId(user, out var userId);
    await mediator.SendAsync(new LogoutCommand(userId), cancellationToken).ConfigureAwait(false);
    return TypedResults.NoContent();
  }
}
