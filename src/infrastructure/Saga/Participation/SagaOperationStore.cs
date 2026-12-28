using Microsoft.EntityFrameworkCore;

namespace Commons.Messaging.Sagas;

public sealed class SagaOperationStore<TContext>(TContext context, TimeProvider clock) : ISagaOperationStore
  where TContext : DbContext
{
  private const int LockTimeoutInMilliseconds = 8000;

  public async Task<ISagaTransaction> BeginAsync(string lockName, CancellationToken cancellationToken)
  {
    var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    try
    {
      await context.Database
        .ExecuteSqlAsync(
          $"""
          DECLARE @result int;
          EXEC @result = sp_getapplock @Resource = {lockName}, @LockMode = 'Exclusive',
            @LockOwner = 'Transaction', @LockTimeout = {LockTimeoutInMilliseconds};
          IF @result < 0 THROW 50001, 'Saga lock timeout', 1;
          """,
          cancellationToken)
        .ConfigureAwait(false);
      return new SagaTransaction(transaction);
    }
    catch
    {
      await transaction.DisposeAsync().ConfigureAwait(false);
      throw;
    }
  }

  public async Task<SagaOperation?> FindAsync(Guid sagaId, string operation, CancellationToken cancellationToken) =>
    await context.Set<SagaOperation>()
      .FirstOrDefaultAsync(
        item => item.SagaId == sagaId && item.Operation.CompareTo(operation) == 0, cancellationToken)
      .ConfigureAwait(false);

  public async Task AddAsync(SagaOperation operation, CancellationToken cancellationToken)
  {
    operation.CreatedAt = clock.GetUtcNow().UtcDateTime;
    context.Add(operation);
    await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task ReleaseAsync(SagaOperation operation, CancellationToken cancellationToken)
  {
    operation.ReleasedAt = clock.GetUtcNow().UtcDateTime;
    if (context.Entry(operation).State == EntityState.Detached)
    {
      await AddAsync(operation, cancellationToken).ConfigureAwait(false);
      return;
    }

    await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task<bool> IsUsedByAnotherSagaAsync(SagaOperation operation, CancellationToken cancellationToken) =>
    await context.Set<SagaOperation>()
      .AnyAsync(
        item => item.SagaId != operation.SagaId
          && item.Operation.CompareTo(operation.Operation) == 0
          && item.ResourceId!.CompareTo(operation.ResourceId) == 0
          && item.ReleasedAt == null,
        cancellationToken)
      .ConfigureAwait(false);
}
