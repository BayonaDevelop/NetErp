using Commons.Mediator;
using Commons.Messaging;
using Identity.Application.Contracts;

namespace Identity.Application.Registration;

/// <summary>
/// Si falla no responde: quien orquesta la saga vuelve a enviar el mensaje.
/// </summary>
public sealed class ReleaseUserHandler(IMediator mediator, IMessageSender sender) : IMessageHandler<ReleaseUser>
{
  public async Task HandleAsync(ReleaseUser message, CancellationToken cancellationToken)
  {
    await mediator
      .SendAsync(new ReleaseUserCommand(message.SagaId, message.CompanyId), cancellationToken)
      .ConfigureAwait(false);
    await sender.SendAsync(new UserReleased(message.SagaId), cancellationToken).ConfigureAwait(false);
  }
}
