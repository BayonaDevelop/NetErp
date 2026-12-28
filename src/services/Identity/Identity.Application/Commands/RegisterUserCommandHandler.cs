using Commons.ExceptionHandlers;
using Commons.Mediator;
using Identity.Application.Common;
using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using Saga.Participation;

namespace Identity.Application.Commands;

/// <summary>
/// Crea el usuario de una saga una sola vez: si el mensaje se repite, devuelve el usuario ya creado.
/// </summary>
public sealed class RegisterUserCommandHandler(ISagaOperationStore operations, IUserRepository repository)
  : ICommandHandler<RegisterUserCommand, Guid>
{
  public async Task<Guid> HandleAsync(RegisterUserCommand command, CancellationToken cancellationToken)
  {
    var transaction = await operations
      .BeginAsync(UserRegistration.LockName(command.SagaId), cancellationToken)
      .ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
      var previous = await operations
        .FindAsync(command.SagaId, UserRegistration.Operation, cancellationToken)
        .ConfigureAwait(false);
      if (previous is not null)
      {
        return previous.ReleasedAt is null
          ? Guid.Parse(previous.ResourceId!)
          : throw new InconsistentDataException($"The user of saga {command.SagaId} was already released.");
      }

      var user = new User
      {
        Id = Guid.CreateVersion7(),
        Email = command.Email,
        PasswordHash = command.PasswordHash,
        CompanyId = command.CompanyId,
        UserRoles = [new UserRole { RoleId = command.RoleId }]
      };
      await repository.AddAsync(user, cancellationToken).ConfigureAwait(false);
      await operations
        .AddAsync(
          new SagaOperation
          {
            SagaId = command.SagaId,
            Operation = UserRegistration.Operation,
            ResourceId = user.Id.ToString(),
            IsNew = true
          },
          cancellationToken)
        .ConfigureAwait(false);
      await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
      return user.Id;
    }
  }
}
