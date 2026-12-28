using Company.Application.Contracts;
using Company.Application.Saga;
using Saga.Messaging;
using Saga.Orchestration;

namespace Company.Application.MessageHandlers;

public sealed class AddressReleasedHandler(ISagaStore<CompanyRegistrationSaga> store, TimeProvider clock) : IMessageHandler<AddressReleased>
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
