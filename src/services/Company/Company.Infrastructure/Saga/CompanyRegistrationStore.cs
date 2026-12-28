using Company.Application.Saga;
using Company.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Saga.Messaging;
using Saga.Orchestration;

namespace Company.Infrastructure.Saga;

/// <summary>
/// Guarda o borra la empresa en la misma transacción que la saga de su alta.
/// </summary>
public sealed class CompanyRegistrationStore(CompanyDbContext context, IMessageOutbox outbox)
  : SagaStore<CompanyRegistrationSaga, CompanyDbContext>(context, outbox)
{
  protected override async Task ApplyChangesAsync(CompanyRegistrationSaga saga, CancellationToken cancellationToken)
  {
    if (saga.CompanyToSave is { } company)
    {
      Context.Companies.Add(company);
      await Context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      saga.CompanySaved(company.Id);
    }

    if (saga.CompanyToDelete is { } companyId)
    {
      await Context.Companies.Where(item => item.Id == companyId).ExecuteDeleteAsync(cancellationToken)
        .ConfigureAwait(false);
    }
  }
}
