using Commons.Messaging;
using Commons.Messaging.Contracts;

namespace Company.Test.Integration;

internal sealed class FakeMessageSender(FakeBus bus) : IMessageSender
{
  public async Task SendAsync(ISagaMessage message, CancellationToken cancellationToken) =>
    await bus.DeliverAsync(message, cancellationToken).ConfigureAwait(false);
}
