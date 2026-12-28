using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Saga.Orchestration;

/// <summary>
/// Atiende las sagas cuyo plazo se cumplió. Cada una usa su propio ámbito: el fallo de una no afecta a las demás.
/// </summary>
public sealed class SagaRecovery<TSaga>(
  ISagaStore<TSaga> store, IServiceScopeFactory scopes, TimeProvider clock, ILogger<SagaRecovery<TSaga>> logger)
  where TSaga : class, ISaga<TSaga>
{
  public async Task RunAsync(CancellationToken cancellationToken)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    foreach (var id in await store.ListPendingAsync(now, cancellationToken).ConfigureAwait(false))
    {
      try
      {
        await RetryAsync(id, now, cancellationToken).ConfigureAwait(false);
      }
      catch (Exception exception) when (exception is not OperationCanceledException)
      {
        logger.LogError(exception, "Saga {SagaId} could not be retried", id);
      }
    }
  }

  private async Task RetryAsync(Guid id, DateTime now, CancellationToken cancellationToken)
  {
    var scope = scopes.CreateAsyncScope();
    await using (scope.ConfigureAwait(false))
    {
      var scopedStore = scope.ServiceProvider.GetRequiredService<ISagaStore<TSaga>>();
      var saga = await scopedStore.FindAsync(id, cancellationToken).ConfigureAwait(false);
      if (saga is null || !saga.Retry(now))
      {
        return;
      }

      await scopedStore.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
      if (saga.IsReleaseStuck)
      {
        saga.LogPendingRelease(logger);
      }
    }
  }
}
