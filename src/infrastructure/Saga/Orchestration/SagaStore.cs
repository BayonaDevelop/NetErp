using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Saga.Messaging;

namespace Saga.Orchestration;

/// <summary>
/// Guarda una saga y sus mensajes junto con los datos propios de la spec, que cada una indica en
/// <see cref="ApplyChangesAsync"/>.
/// </summary>
public abstract class SagaStore<TSaga, TContext>(TContext context, IMessageOutbox outbox) : ISagaStore<TSaga>
  where TSaga : class, ISaga<TSaga>
  where TContext : DbContext
{
  private const int BatchSize = 50;
  private static readonly int[] DuplicateKeyErrors = [2601, 2627];

  protected TContext Context { get; } = context;

  public async Task CreateAsync(TSaga saga, CancellationToken cancellationToken)
  {
    Context.Set<SagaInstance>().Add(saga.Instance);
    await Context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task<TSaga?> FindAsync(Guid id, CancellationToken cancellationToken)
  {
    var instance = await Context.Set<SagaInstance>().AsNoTracking()
      .FirstOrDefaultAsync(saga => saga.Id == id, cancellationToken)
      .ConfigureAwait(false);
    return instance is null ? null : TSaga.Restore(instance);
  }

  public async Task<IReadOnlyList<Guid>> ListPendingAsync(DateTime now, CancellationToken cancellationToken)
  {
    var sagaType = TSaga.SagaType;
    return await Context.Set<SagaInstance>()
      .Where(saga => saga.SagaType.CompareTo(sagaType) == 0 && saga.NextAttemptAt <= now)
      .OrderBy(saga => saga.NextAttemptAt)
      .Select(saga => saga.Id)
      .Take(BatchSize)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<SagaSaveResult> SaveAsync(TSaga saga, CancellationToken cancellationToken)
  {
    Context.ChangeTracker.Clear();
    var transaction = await Context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
      try
      {
        Context.Set<SagaInstance>().Update(saga.Instance);
        await ApplyChangesAsync(saga, cancellationToken).ConfigureAwait(false);
        foreach (var message in saga.Messages)
        {
          await outbox.EnqueueAsync(message, cancellationToken).ConfigureAwait(false);
        }

        await outbox.CommitAsync(cancellationToken).ConfigureAwait(false);
        return SagaSaveResult.Saved;
      }
      catch (DbUpdateConcurrencyException)
      {
        return SagaSaveResult.Conflict;
      }
      catch (DbUpdateException exception) when (IsDuplicateKey(exception))
      {
        return SagaSaveResult.DuplicateKey;
      }
    }
  }

  /// <summary>
  /// Cambia los datos de la spec dentro de la transacción de la saga. Puede agregarle mensajes.
  /// </summary>
  protected abstract Task ApplyChangesAsync(TSaga saga, CancellationToken cancellationToken);

  private static bool IsDuplicateKey(DbUpdateException exception) =>
    exception.InnerException is SqlException sqlException && DuplicateKeyErrors.Contains(sqlException.Number);
}
