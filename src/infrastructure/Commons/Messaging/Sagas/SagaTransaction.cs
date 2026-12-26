using Microsoft.EntityFrameworkCore.Storage;

namespace Commons.Messaging.Sagas;

internal sealed class SagaTransaction(IDbContextTransaction transaction) : ISagaTransaction
{
  public async Task CommitAsync(CancellationToken cancellationToken) =>
    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

  public async ValueTask DisposeAsync() => await transaction.DisposeAsync().ConfigureAwait(false);
}
