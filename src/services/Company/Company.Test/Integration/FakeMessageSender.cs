using Saga.Contracts;
using Saga.Messaging;

namespace Company.Test.Integration;

internal sealed class FakeMessageSender(FakeBus bus) : IMessageSender
{
  public async Task SendAsync(ISagaMessage message, CancellationToken cancellationToken) =>
    await bus.DeliverAsync(message, cancellationToken).ConfigureAwait(false);
}
