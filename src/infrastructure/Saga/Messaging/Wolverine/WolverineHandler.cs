using Commons.Messaging.Contracts;

namespace Commons.Messaging.Wolverine;

public sealed class WolverineHandler<TMessage>(MessageDispatcher dispatcher) where TMessage : class, ISagaMessage
{
  public async Task HandleAsync(TMessage message, CancellationToken cancellationToken) =>
    await dispatcher.DispatchAsync(message, cancellationToken).ConfigureAwait(false);
}
