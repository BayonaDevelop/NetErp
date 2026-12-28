using Commons.Messaging.Contracts;
using MassTransit;

namespace Commons.Messaging.MassTransit;

public sealed class MassTransitConsumer<TMessage>(MessageDispatcher dispatcher) : IConsumer<TMessage>
  where TMessage : class, ISagaMessage
{
  public async Task Consume(ConsumeContext<TMessage> context) =>
    await dispatcher.DispatchAsync(context.Message, context.CancellationToken).ConfigureAwait(false);
}
