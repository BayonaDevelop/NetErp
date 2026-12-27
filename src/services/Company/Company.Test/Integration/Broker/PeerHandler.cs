using Commons.Messaging;
using Commons.Messaging.Contracts;

namespace Company.Test.Integration.Broker;

internal sealed class PeerHandler<TMessage>(ReceivedMessages received, IMessageSender sender)
  : IMessageHandler<TMessage> where TMessage : class, ISagaMessage
{
  public async Task HandleAsync(TMessage message, CancellationToken cancellationToken)
  {
    received.Add(message);
    if (received.FindAnswer(message) is { } answer)
    {
      await sender.SendAsync(answer, cancellationToken).ConfigureAwait(false);
    }
  }
}
