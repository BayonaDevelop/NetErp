using Commons.EndPoints;
using Commons.Mediator;
using Identity.Application.Commands;
using Identity.Application.Dto.Requests;
using Identity.Application.Dto.Responses;
using Identity.Application.Resources;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Identity.Api.Endpoints;

public sealed class CreateUserEndpoint : IEndpoint
{
  internal static readonly Guid UserIdExample = Guid.Parse("0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70");

  private static readonly CreateUserDTO RequestExample = new()
  {
    Email = "ana@empresa.mx",
    Password = "Secreta123",
    CompanyId = 1,
    RoleId = 2,
    IsActive = true
  };

  public void Map(IEndpointRouteBuilder routes) =>
    routes.MapPost("/users", HandleAsync)
      .WithTags(EndpointTags.Users)
      .WithName("CreateUser")
      .WithSummary(IdentityMessages.CreateUserSummary)
      .WithDescription(IdentityMessages.CreateUserDescription)
      .AddEndpointFilter<ValidationFilter<CreateUserDTO>>()
      .ProducesValidationProblem()
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithRequestExample(RequestExample)
      .WithResponseExample(StatusCodes.Status201Created, new UserIdDTO(UserIdExample));

  private static async Task<Created<UserIdDTO>> HandleAsync(
    CreateUserDTO user, IMediator mediator, HttpRequest request, CancellationToken cancellationToken)
  {
    var created = await mediator.SendAsync(new CreateUserCommand(user), cancellationToken).ConfigureAwait(false);
    return TypedResults.Created($"{request.Path}/{created.Id}", created);
  }
}
