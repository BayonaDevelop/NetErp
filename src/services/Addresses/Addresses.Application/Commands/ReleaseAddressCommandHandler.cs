using System.Globalization;
using Addresses.Application.Common;
using Addresses.Domain.Repositories;
using Commons.Mediator;
using Saga.Participation;

namespace Addresses.Application.Commands;

/// <summary>
/// Borra la dirección que creó una saga, si ninguna otra la usa. Si todavía no la creó, deja constancia para
/// rechazar el alta que llegue después.
/// </summary>
public sealed class ReleaseAddressCommandHandler(ISagaOperationStore operations, IAddressRepository repository)
  : ICommandHandler<ReleaseAddressCommand, bool>
{
  public async Task<bool> HandleAsync(ReleaseAddressCommand command, CancellationToken cancellationToken)
  {
    var transaction = await operations.BeginAsync(AddressRegistration.LockName, cancellationToken)
      .ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
      var operation = await operations
        .FindAsync(command.SagaId, AddressRegistration.Operation, cancellationToken)
        .ConfigureAwait(false)
        ?? new SagaOperation { SagaId = command.SagaId, Operation = AddressRegistration.Operation };
      if (operation.ReleasedAt is not null)
      {
        return false;
      }

      var isDeleted = operation.IsNew
        && !await operations.IsUsedByAnotherSagaAsync(operation, cancellationToken).ConfigureAwait(false)
        && await repository
          .DeleteAsync(long.Parse(operation.ResourceId!, CultureInfo.InvariantCulture), cancellationToken)
          .ConfigureAwait(false);
      await operations.ReleaseAsync(operation, cancellationToken).ConfigureAwait(false);
      await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
      return isDeleted;
    }
  }
}
