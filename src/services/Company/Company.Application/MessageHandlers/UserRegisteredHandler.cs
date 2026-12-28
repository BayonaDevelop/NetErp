using Company.Application.Contracts;
using Company.Application.Saga;
using Saga.Messaging;
using Saga.Orchestration;

namespace Company.Application.MessageHandlers;

public sealed class UserRegisteredHandler(ISagaStore<CompanyRegistrationSaga> store, TimeProvider clock) : IMessageHandler<UserRegistered>
{
  public async Task HandleAsync(UserRegistered message, CancellationToken cancellationToken)
  {
    var saga = await store.FindAsync(message.SagaId, cancellationToken).ConfigureAwait(false);
    if (saga?.UserRegistered(message, clock.GetUtcNow().UtcDateTime) == true)
    {
      await store.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
    }
  }
}
