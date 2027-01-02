using Commons.EndPoints;
using Commons.Mediator;
using Identity.Application.Commands;
using Identity.Application.Dto.Requests;
using Identity.Application.Dto.Responses;
using Identity.Application.Resources;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Identity.Api.Endpoints;

public sealed class LoginEndpoint : IEndpoint
{
  internal static readonly TokensDTO TokensExample = new(
    "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...", "Bearer", 600, "q3J9yX0m2c8tV4nA7bK1wE5rT6uI9oP0aS2dF3gH4jk");

  private static readonly LoginResponseDTO ResponseExample = new(
    CreateUserEndpoint.UserIdExample, TokensExample.AccessToken, TokensExample.TokenType, TokensExample.ExpiresIn,
    TokensExample.RefreshToken);

  private static readonly LoginDTO RequestExample = new()
  {
    Email = "ana@empresa.mx",
    Password = "Secreta123"
  };

  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPost("/login", HandleAsync)
      .WithTags(EndpointTags.Session)
      .WithName("Login")
      .WithSummary(IdentityMessages.LoginSummary)
      .WithDescription(IdentityMessages.LoginDescription)
      .AddEndpointFilter<ValidationFilter<LoginDTO>>()
      .ProducesValidationProblem()
      .ProducesProblem(StatusCodes.Status401Unauthorized)
      .ProducesProblem(StatusCodes.Status429TooManyRequests)
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithRequestExample(RequestExample)
      .WithResponseExample(StatusCodes.Status200OK, ResponseExample);

  private static async Task<Ok<LoginResponseDTO>> HandleAsync(
    LoginDTO credentials, IMediator mediator, CancellationToken cancellationToken) =>
    TypedResults.Ok(
      await mediator.SendAsync(new LoginCommand(credentials), cancellationToken).ConfigureAwait(false));
}
