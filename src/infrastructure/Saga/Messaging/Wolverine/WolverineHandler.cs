using Saga.Contracts;

namespace Saga.Messaging.Wolverine;

public sealed class WolverineHandler<TMessage>(MessageDispatcher dispatcher) where TMessage : class, ISagaMessage
{
  public async Task HandleAsync(TMessage message, CancellationToken cancellationToken) =>
    await dispatcher.DispatchAsync(message, cancellationToken).ConfigureAwait(false);
}
