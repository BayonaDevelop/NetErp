using Commons.Messaging;
using Company.Application.Contracts;

namespace Company.Application.Registration.Saga;

public sealed class UserReleasedHandler(ISagaStore store, TimeProvider clock) : IMessageHandler<UserReleased>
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
