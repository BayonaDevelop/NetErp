using Commons.Mediator;
using Commons.Messaging;
using Identity.Application.Contracts;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Registration;

public sealed class RegisterUserHandler(
  IMediator mediator, IMessageSender sender, ILogger<RegisterUserHandler> logger) : IMessageHandler<RegisterUser>
{
  public async Task HandleAsync(RegisterUser message, CancellationToken cancellationToken)
  {
    RegisterUserCommand command = new(
      message.SagaId, message.CompanyId, message.Email, message.PasswordHash, message.RoleId);
    var result = await MessageResult<Guid?>
      .FromAsync(async () => await mediator.SendAsync(command, cancellationToken).ConfigureAwait(false), logger)
      .ConfigureAwait(false);
    await sender
      .SendAsync(
        new UserRegistered(message.SagaId, result.Outcome, result.Errors, result.Value), cancellationToken)
      .ConfigureAwait(false);
  }
}
