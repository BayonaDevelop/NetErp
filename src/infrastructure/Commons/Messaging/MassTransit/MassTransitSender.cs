using Commons.Messaging.Contracts;
using MassTransit;

namespace Commons.Messaging.MassTransit;

/// <summary>
/// Usa <see cref="IBus"/>, que no pasa por el outbox.
/// </summary>
public sealed class MassTransitSender(IBus bus, MessagingSettings settings, MessagingBuilder messaging)
  : IMessageSender
{
  public async Task SendAsync(ISagaMessage message, CancellationToken cancellationToken)
  {
    var type = message.GetType();
    var route = messaging.FindRoute(type);
    var endpoint = await bus
      .GetSendEndpoint(new Uri($"queue:{QueueNames.For(type, settings.QueuePrefix)}"))
      .ConfigureAwait(false);
    await endpoint
      .Send(message, type, Pipe.Execute<SendContext>(context => context.TimeToLive = route.TimeToLive), cancellationToken)
      .ConfigureAwait(false);
  }
}
