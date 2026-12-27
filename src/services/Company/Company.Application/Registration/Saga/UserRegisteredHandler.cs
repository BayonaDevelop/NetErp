using Commons.Messaging;
using Company.Application.Contracts;

namespace Company.Application.Registration.Saga;

public sealed class UserRegisteredHandler(ISagaStore store, TimeProvider clock) : IMessageHandler<UserRegistered>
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
