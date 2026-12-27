using Commons.Messaging;
using Company.Application.Contracts;

namespace Company.Application.Registration.Saga;

public sealed class UserValidatedHandler(ISagaStore store, TimeProvider clock) : IMessageHandler<UserValidated>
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
