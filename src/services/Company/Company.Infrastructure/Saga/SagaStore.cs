using Commons.Messaging;
using Company.Application.Registration.Saga;
using Company.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Company.Infrastructure.Saga;

public sealed class SagaStore(CompanyDbContext context, IMessageOutbox outbox) : ISagaStore
{
  private const int BatchSize = 50;
  private static readonly int[] DuplicateKeyErrors = [2601, 2627];

  public async Task CreateAsync(CompanyRegistrationSaga saga, CancellationToken cancellationToken)
  {
    context.Sagas.Add(saga.Instance);
    await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task<CompanyRegistrationSaga?> FindAsync(Guid id, CancellationToken cancellationToken)
  {
    var instance = await context.Sagas.AsNoTracking()
      .FirstOrDefaultAsync(saga => saga.Id == id, cancellationToken)
      .ConfigureAwait(false);
    return instance is null ? null : new CompanyRegistrationSaga(instance);
  }

  public async Task<IReadOnlyList<Guid>> ListPendingAsync(DateTime now, CancellationToken cancellationToken) =>
    await context.Sagas
      .Where(saga => saga.SagaType.CompareTo(CompanyRegistrationSaga.SagaType) == 0 && saga.NextAttemptAt <= now)
      .OrderBy(saga => saga.NextAttemptAt)
      .Select(saga => saga.Id)
      .Take(BatchSize)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

  public async Task<SagaSaveResult> SaveAsync(CompanyRegistrationSaga saga, CancellationToken cancellationToken)
  {
    context.ChangeTracker.Clear();
    var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
      try
      {
        context.Sagas.Update(saga.Instance);
        await ApplyCompanyChangesAsync(saga, cancellationToken).ConfigureAwait(false);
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
        return SagaSaveResult.DuplicateCompany;
      }
    }
  }

  private async Task ApplyCompanyChangesAsync(CompanyRegistrationSaga saga, CancellationToken cancellationToken)
  {
    if (saga.CompanyToSave is { } company)
    {
      context.Companies.Add(company);
      await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      saga.CompanySaved(company.Id);
    }

    if (saga.CompanyToDelete is { } companyId)
    {
      await context.Companies.Where(item => item.Id == companyId).ExecuteDeleteAsync(cancellationToken)
        .ConfigureAwait(false);
    }
  }

  private static bool IsDuplicateKey(DbUpdateException exception) =>
    exception.InnerException is SqlException sqlException && DuplicateKeyErrors.Contains(sqlException.Number);
}
