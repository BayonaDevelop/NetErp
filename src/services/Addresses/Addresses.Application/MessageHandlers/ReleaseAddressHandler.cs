using Addresses.Application.Commands;
using Addresses.Application.Contracts;
using Commons.Mediator;
using Saga.Messaging;

namespace Addresses.Application.MessageHandlers;

/// <summary>
/// Si falla no responde: quien orquesta la saga vuelve a enviar el mensaje.
/// </summary>
public sealed class ReleaseAddressHandler(IMediator mediator, IMessageSender sender) : IMessageHandler<ReleaseAddress>
{
  public async Task HandleAsync(ReleaseAddress message, CancellationToken cancellationToken)
  {
    await mediator.SendAsync(new ReleaseAddressCommand(message.SagaId), cancellationToken).ConfigureAwait(false);
    await sender.SendAsync(new AddressReleased(message.SagaId), cancellationToken).ConfigureAwait(false);
  }
}
