using Addresses.Application.Commands;
using Addresses.Application.Contracts;
using Addresses.Application.Dto.Requests;
using Commons.Mediator;
using Microsoft.Extensions.Logging;
using Saga.Messaging;

namespace Addresses.Application.MessageHandlers;

public sealed class RegisterAddressHandler(
  IMediator mediator, IMessageSender sender, ILogger<RegisterAddressHandler> logger)
  : IMessageHandler<RegisterAddress>
{
  public async Task HandleAsync(RegisterAddress message, CancellationToken cancellationToken)
  {
    RegisterAddressCommand command = new(message.SagaId, ToRequest(message.Address));
    var result = await MessageResult<long?>
      .FromAsync(async () => await mediator.SendAsync(command, cancellationToken).ConfigureAwait(false), logger)
      .ConfigureAwait(false);
    await sender
      .SendAsync(
        new AddressRegistered(message.SagaId, result.Outcome, result.Errors, result.Value), cancellationToken)
      .ConfigureAwait(false);
  }

  private static CreateAddressDTO ToRequest(AddressDataDTO address) => new()
  {
    ZipCode = address.ZipCode,
    InternalNumber = address.InternalNumber,
    ExternalNumber = address.ExternalNumber,
    Indications = address.Indications,
    Street = ToRequest(address.Street),
    StreetA = ToRequest(address.StreetA),
    StreetB = ToRequest(address.StreetB)
  };

  private static AddressStreetDTO? ToRequest(AddressStreetDataDTO? street) =>
    street is null
      ? null
      : new AddressStreetDTO
      {
        Name = street.Name,
        SettlementName = street.SettlementName,
        SettlementTypeId = street.SettlementTypeId,
        LocalityId = street.LocalityId
      };
}
