using Commons.Mediator;
using Identity.Application.Common;
using Identity.Domain.Repositories;
using Saga.Participation;

namespace Identity.Application.Commands;

/// <summary>
/// Borra el usuario que creó una saga. Si todavía no lo creó, deja constancia para rechazar el alta que llegue después.
/// </summary>
public sealed class ReleaseUserCommandHandler(ISagaOperationStore operations, IUserRepository repository)
  : ICommandHandler<ReleaseUserCommand, bool>
{
  public async Task<bool> HandleAsync(ReleaseUserCommand command, CancellationToken cancellationToken)
  {
    var transaction = await operations
      .BeginAsync(UserRegistration.LockName(command.SagaId), cancellationToken)
      .ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
      var operation = await operations
        .FindAsync(command.SagaId, UserRegistration.Operation, cancellationToken)
        .ConfigureAwait(false)
        ?? new SagaOperation { SagaId = command.SagaId, Operation = UserRegistration.Operation };
      if (operation.ReleasedAt is not null)
      {
        return false;
      }

      var isDeleted = operation.ResourceId is { } userId
        && command.CompanyId is { } companyId
        && await repository.DeleteAsync(Guid.Parse(userId), companyId, cancellationToken).ConfigureAwait(false);
      await operations.ReleaseAsync(operation, cancellationToken).ConfigureAwait(false);
      await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
      return isDeleted;
    }
  }
}
