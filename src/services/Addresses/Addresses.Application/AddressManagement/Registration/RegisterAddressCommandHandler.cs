using System.Globalization;
using Addresses.Application.AddressManagement.CreateAddress;
using Commons.ExceptionHandlers;
using Commons.Mediator;
using Commons.Messaging.Sagas;
using FluentValidation;

namespace Addresses.Application.AddressManagement.Registration;

/// <summary>
/// Registra la dirección de una saga una sola vez: si el mensaje se repite, devuelve la misma dirección.
/// </summary>
public sealed class RegisterAddressCommandHandler(
  ISagaOperationStore operations, IMediator mediator, IValidator<CreateAddressDTO> validator)
  : ICommandHandler<RegisterAddressCommand, long>
{
  public async Task<long> HandleAsync(RegisterAddressCommand command, CancellationToken cancellationToken)
  {
    var transaction = await operations.BeginAsync(AddressRegistration.LockName, cancellationToken)
      .ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
      var previous = await operations
        .FindAsync(command.SagaId, AddressRegistration.Operation, cancellationToken)
        .ConfigureAwait(false);
      if (previous is not null)
      {
        return previous.ReleasedAt is null
          ? long.Parse(previous.ResourceId!, CultureInfo.InvariantCulture)
          : throw new InconsistentDataException($"The address of saga {command.SagaId} was already released.");
      }

      await validator.ValidateAndThrowAsync(command.Address, cancellationToken).ConfigureAwait(false);
      var address = await mediator.SendAsync(new CreateAddressCommand(command.Address), cancellationToken)
        .ConfigureAwait(false);
      await operations
        .AddAsync(
          new SagaOperation
          {
            SagaId = command.SagaId,
            Operation = AddressRegistration.Operation,
            ResourceId = address.Id.ToString(CultureInfo.InvariantCulture),
            IsNew = address.IsNew
          },
          cancellationToken)
        .ConfigureAwait(false);
      await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
      return address.Id;
    }
  }
}
