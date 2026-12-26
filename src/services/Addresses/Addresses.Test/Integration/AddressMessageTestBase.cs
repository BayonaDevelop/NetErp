using Addresses.Application.Contracts;
using Commons.Messaging;
using Commons.Messaging.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Addresses.Test.Integration;

public abstract class AddressMessageTestBase : CreateAddressTestBase
{
  protected const string NewStreet = "Calle Nueva";

  protected async Task<AddressRegistered> RegisterAsync(
    Guid sagaId, AddressDataDTO address, string language = "es-MX") =>
    await HandleAsync<RegisterAddress, AddressRegistered>(new RegisterAddress(sagaId, language, address))
      .ConfigureAwait(false);

  protected async Task ReleaseAsync(Guid sagaId) =>
    await HandleAsync<ReleaseAddress, AddressReleased>(new ReleaseAddress(sagaId, "es-MX")).ConfigureAwait(false);

  protected AddressDataDTO NewAddress(string streetName = ExistingStreet, long? localityId = null) =>
    new(
      TestData.ZipCode, "4B", "123", "Portón negro",
      new AddressStreetDataDTO(
        streetName, ExistingSettlement, Hierarchy.SettlementTypeId, localityId ?? Hierarchy.LocalityId),
      null, null);

  /// <summary>
  /// Entrega el mensaje como lo haría el bus y devuelve la última respuesta de esa saga.
  /// </summary>
  private async Task<TAnswer> HandleAsync<TMessage, TAnswer>(TMessage message)
    where TMessage : class, ISagaMessage where TAnswer : ISagaMessage
  {
    await Factory.Services.GetRequiredService<MessageDispatcher>().DispatchAsync(message, CancellationToken.None)
      .ConfigureAwait(false);
    return Factory.Sender.Sent.OfType<TAnswer>().Last(answer => answer.SagaId == message.SagaId);
  }
}
