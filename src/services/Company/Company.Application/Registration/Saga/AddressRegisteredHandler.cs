using System.Globalization;
using Commons.I18n;
using Commons.Messaging;
using Commons.Messaging.Contracts;
using Company.Application.Contracts;
using Company.Application.Resources;
using CompanyEntity = Company.Domain.Entities.Company;

namespace Company.Application.Registration.Saga;

public sealed class AddressRegisteredHandler(ISagaStore store, TimeProvider clock, ResxLocalizer localizer)
  : IMessageHandler<AddressRegistered>
{
  public async Task HandleAsync(AddressRegistered message, CancellationToken cancellationToken)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    var saga = await store.FindAsync(message.SagaId, cancellationToken).ConfigureAwait(false);
    if (saga?.AddressRegistered(message, now) != true)
    {
      return;
    }

    var result = await store.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
    if (result == SagaSaveResult.DuplicateCompany)
    {
      await RejectCompanyAsync(message.SagaId, now, cancellationToken).ConfigureAwait(false);
    }
  }

  private async Task RejectCompanyAsync(Guid sagaId, DateTime now, CancellationToken cancellationToken)
  {
    var saga = await store.FindAsync(sagaId, cancellationToken).ConfigureAwait(false);
    if (saga is null)
    {
      return;
    }

    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(saga.Instance.Language);
    MessageErrorDTO error = new(nameof(CompanyEntity.Rfc), localizer[CompanyMessages.CompanyAlreadyExists]);
    if (saga.CompanyRejected(error, now))
    {
      await store.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
    }
  }
}
