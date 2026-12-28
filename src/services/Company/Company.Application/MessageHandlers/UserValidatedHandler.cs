using Company.Application.Contracts;
using Company.Application.Saga;
using Saga.Messaging;
using Saga.Orchestration;

namespace Company.Application.MessageHandlers;

public sealed class UserValidatedHandler(ISagaStore<CompanyRegistrationSaga> store, TimeProvider clock) : IMessageHandler<UserValidated>
{
  public async Task HandleAsync(UserValidated message, CancellationToken cancellationToken)
  {
    var saga = await store.FindAsync(message.SagaId, cancellationToken).ConfigureAwait(false);
    if (saga?.UserValidated(message, clock.GetUtcNow().UtcDateTime) == true)
    {
      await store.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
    }
  }
}
