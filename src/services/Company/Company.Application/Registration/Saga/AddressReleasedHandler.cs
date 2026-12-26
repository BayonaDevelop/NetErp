using Commons.Messaging;
using Company.Application.Contracts;

namespace Company.Application.Registration.Saga;

public sealed class AddressReleasedHandler(ISagaStore store, TimeProvider clock) : IMessageHandler<AddressReleased>
{
  public async Task HandleAsync(AddressReleased message, CancellationToken cancellationToken)
  {
    var saga = await store.FindAsync(message.SagaId, cancellationToken).ConfigureAwait(false);
    if (saga?.AddressReleased(clock.GetUtcNow().UtcDateTime) == true)
    {
      await store.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
    }
  }
}
