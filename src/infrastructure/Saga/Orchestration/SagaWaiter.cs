using Commons.ExceptionHandlers;

namespace Saga.Orchestration;

/// <summary>
/// Espera a que la saga avance. El límite cuenta desde que empezó la petición, no desde cada espera.
/// </summary>
public sealed class SagaWaiter<TSaga>(ISagaStore<TSaga> store, SagaTimeouts timeouts)
  where TSaga : class, ISaga<TSaga>
{
  private readonly long _startedAt = TimeProvider.System.GetTimestamp();

  public async Task<TSaga> WaitAsync(
    Guid sagaId, Func<TSaga, bool> isReady, TimeSpan limit, CancellationToken cancellationToken)
  {
    var waitStartedAt = TimeProvider.System.GetTimestamp();
    while (true)
    {
      var saga = await store.FindAsync(sagaId, cancellationToken).ConfigureAwait(false);
      if (saga is not null && isReady(saga))
      {
        return saga;
      }

      if (TimeProvider.System.GetElapsedTime(waitStartedAt) >= limit
        || TimeProvider.System.GetElapsedTime(_startedAt) >= timeouts.Request)
      {
        throw new ServiceUnavailableException(new TimeoutException($"Saga {sagaId} did not answer in time."));
      }

      await Task.Delay(timeouts.PollingInterval, cancellationToken).ConfigureAwait(false);
    }
  }
}
