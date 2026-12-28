using Company.Application.Contracts;
using Company.Application.Saga;
using Saga.Messaging;
using Saga.Orchestration;

namespace Company.Application.MessageHandlers;

public sealed class UserReleasedHandler(ISagaStore<CompanyRegistrationSaga> store, TimeProvider clock) : IMessageHandler<UserReleased>
{
  public async Task HandleAsync(UserReleased message, CancellationToken cancellationToken)
  {
    var saga = await store.FindAsync(message.SagaId, cancellationToken).ConfigureAwait(false);
    if (saga?.UserReleased(clock.GetUtcNow().UtcDateTime) == true)
    {
      await store.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
    }
  }
}
