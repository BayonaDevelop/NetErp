using Commons.Messaging.Sagas;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Company.Application.Registration.Saga;

/// <summary>
/// Atiende las sagas cuyo plazo se cumplió. Cada una usa su propio ámbito: el fallo de una no afecta a las demás.
/// </summary>
public sealed class SagaRecovery(
  ISagaStore store, IServiceScopeFactory scopes, TimeProvider clock, ILogger<SagaRecovery> logger)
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
      var scopedStore = scope.ServiceProvider.GetRequiredService<ISagaStore>();
      var saga = await scopedStore.FindAsync(id, cancellationToken).ConfigureAwait(false);
      if (saga is null || !saga.Retry(now))
      {
        return;
      }

      await scopedStore.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
      AlertIfStuck(saga);
    }
  }

  private void AlertIfStuck(CompanyRegistrationSaga saga)
  {
    if (string.Compare(saga.Status, SagaStatus.Compensating, StringComparison.Ordinal) == 0
      && saga.Instance.Attempts >= CompanyRegistrationSaga.AlertAttempts)
    {
      logger.LogError(
        "Saga {SagaId} still has a pending release after {Attempts} attempts. Company {CompanyId}, address {AddressId}, user {UserId}",
        saga.Id, saga.Instance.Attempts, saga.Data.CompanyId, saga.Data.AddressId, saga.Data.UserId);
    }
  }
}
