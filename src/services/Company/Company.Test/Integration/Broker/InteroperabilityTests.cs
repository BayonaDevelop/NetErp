using System.Text.Json;
using Commons.Messaging.Contracts;
using Company.Application.Contracts;
using AddressesContracts = Addresses.Application.Contracts;
using IdentityContracts = Identity.Application.Contracts;

namespace Company.Test.Integration.Broker;

/// <summary>
/// Un mensaje enviado con una librería llega igual a un servicio que usa la misma u otra, aunque cada servicio
/// tenga su propia copia del contrato.
/// </summary>
[TestFixture(CompanyApiFactory.Wolverine, CompanyApiFactory.Wolverine)]
[TestFixture(CompanyApiFactory.Wolverine, CompanyApiFactory.MassTransit)]
[TestFixture(CompanyApiFactory.MassTransit, CompanyApiFactory.Wolverine)]
[TestFixture(CompanyApiFactory.MassTransit, CompanyApiFactory.MassTransit)]
public sealed class InteroperabilityTests(string senderProvider, string receiverProvider) : BrokerTestBase
{
  private static readonly AddressStreetDataDTO Street = new("Av. Juárez ñ", "Americana", 1, 35);

  private static readonly ISagaMessage[] Messages =
  [
    new ValidateUser(Guid.CreateVersion7(), "es-MX", "ana@empresa.mx", "Contraseña áéíóú 123 €", "ADMIN"),
    new ValidateUser(Guid.CreateVersion7(), "en-US", null, null, "ADMIN"),
    new RegisterAddress(
      Guid.CreateVersion7(), "es-MX",
      new AddressDataDTO("44160", null, "123", "Portón \"verde\" <2>", Street, null, Street with { SettlementTypeId = null })),
    new IdentityContracts.UserValidated(
      Guid.CreateVersion7(), MessageOutcome.Rejected,
      [new MessageErrorDTO("Email", "El correo ya existe."), new MessageErrorDTO("Password", "Mínimo 8.")], null, null),
    new IdentityContracts.UserValidated(Guid.CreateVersion7(), MessageOutcome.Succeeded, [], "AQAAAA==+/", 3),
    new AddressesContracts.AddressRegistered(Guid.CreateVersion7(), MessageOutcome.Succeeded, [], long.MaxValue),
    new IdentityContracts.UserRegistered(Guid.CreateVersion7(), MessageOutcome.Succeeded, [], Guid.CreateVersion7()),
    new IdentityContracts.UserRegistered(Guid.CreateVersion7(), MessageOutcome.Unavailable, [], null)
  ];

  private BrokerPeer _sender = null!;
  private BrokerPeer _receiver = null!;

  /// <summary>
  /// El emisor también escucha una cola, como todos los servicios: Wolverine no envía si no tiene ninguna.
  /// </summary>
  [OneTimeSetUp]
  public async Task StartPeersAsync()
  {
    _receiver = await BrokerPeer.StartAsync(
        Broker, receiverProvider,
        messaging => messaging
          .Handles<IdentityContracts.ValidateUser>()
          .Handles<AddressesContracts.RegisterAddress>()
          .Handles<UserValidated>()
          .Handles<AddressRegistered>()
          .Handles<UserRegistered>(),
        CancellationToken.None)
      .ConfigureAwait(false);
    _sender = await BrokerPeer.StartAsync(
        Broker, senderProvider,
        messaging => messaging
          .Handles<ReleaseUser>()
          .Sends<ValidateUser>(TimeSpan.FromSeconds(30))
          .Sends<RegisterAddress>()
          .Sends<IdentityContracts.UserValidated>()
          .Sends<AddressesContracts.AddressRegistered>()
          .Sends<IdentityContracts.UserRegistered>(),
        CancellationToken.None)
      .ConfigureAwait(false);
  }

  [OneTimeTearDown]
  public async Task StopPeersAsync()
  {
    await _sender.DisposeAsync().ConfigureAwait(false);
    await _receiver.DisposeAsync().ConfigureAwait(false);
  }

  [TestCaseSource(nameof(Messages))]
  public async Task TheMessageArrivesUnchangedAsync(ISagaMessage message)
  {
    await _sender.SendAsync(message, CancellationToken.None).ConfigureAwait(false);

    await Assert.ThatAsync(
        async () => await Task.FromResult(_receiver.Received.Of(message.SagaId).Select(Describe)).ConfigureAwait(false),
        Is.EqualTo([Describe(message)]).After(20).Seconds.PollEvery(50).MilliSeconds)
      .ConfigureAwait(false);
  }

  private static string Describe(ISagaMessage message) =>
    $"{message.GetType().Name} {JsonSerializer.Serialize(message, message.GetType())}";
}
