using Commons.Messaging.Contracts;
using Wolverine;

namespace Commons.Messaging.Wolverine;

public sealed class WolverineSender(IMessageBus bus, MessagingBuilder messaging) : IMessageSender
{
  public async Task SendAsync(ISagaMessage message, CancellationToken cancellationToken)
  {
    DeliveryOptions options = new();
    if (messaging.FindRoute(message.GetType()).TimeToLive is { } timeToLive)
    {
      options.DeliverWithin = timeToLive;
    }

    await bus.SendAsync(message, options).AsTask().WaitAsync(cancellationToken).ConfigureAwait(false);
  }
}
