using Commons.Messaging;
using Commons.Messaging.Contracts;
using Company.Application.Contracts;
using Company.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using AddressesContracts = Addresses.Application.Contracts;

namespace Company.Test.Integration.Broker;

/// <summary>
/// El outbox de cada librería contra el bus, dentro y fuera de un manejador de mensajes.
/// </summary>
[TestFixture(CompanyApiFactory.Wolverine)]
[TestFixture(CompanyApiFactory.MassTransit)]
[Category("CA4")]
public sealed class OutboxTests(string provider) : BrokerTestBase
{
  private BrokerApiFactory _api = null!;
  private BrokerPeer _participant = null!;

  [OneTimeSetUp]
  public async Task StartApiAsync()
  {
    _participant = await BrokerPeer.StartParticipantAsync(Broker, provider, CancellationToken.None)
      .ConfigureAwait(false);
    _api = new BrokerApiFactory(Broker, provider);
    _api.CreateClient().Dispose();
  }

  [OneTimeTearDown]
  public async Task StopApiAsync()
  {
    await _api.DisposeAsync().ConfigureAwait(false);
    await _participant.DisposeAsync().ConfigureAwait(false);
  }

  [SetUp]
  public async Task ResetAsync() => await TestData.ResetAsync(CancellationToken.None).ConfigureAwait(false);

  [Test]
  public async Task ACommittedTransitionIsSentInsideAndOutsideAHandlerAsync()
  {
    var sagaId = await StartSagaAsync().ConfigureAwait(false);
    await AssertReceivedAsync(sagaId, "RegisterAddress").ConfigureAwait(false);

    await AnswerAddressAsync(sagaId).ConfigureAwait(false);

    await AssertReceivedAsync(sagaId, "RegisterAddress", "RegisterUser").ConfigureAwait(false);
  }

  [Test]
  public async Task ARepeatedRfcAllowsAnotherTransitionInTheSameHandlerAsync()
  {
    var first = await StartSagaAsync().ConfigureAwait(false);
    await AnswerAddressAsync(first).ConfigureAwait(false);
    await AssertReceivedAsync(first, "RegisterAddress", "RegisterUser").ConfigureAwait(false);
    var repeated = await StartSagaAsync().ConfigureAwait(false);

    await AnswerAddressAsync(repeated).ConfigureAwait(false);

    await AssertReceivedAsync(repeated, "RegisterAddress", "ReleaseUser", "ReleaseAddress").ConfigureAwait(false);
  }

  [Test]
  public async Task ARevertedTransactionSendsNothingAsync()
  {
    var reverted = Guid.CreateVersion7();
    var scope = _api.Services.CreateAsyncScope();
    await using (scope.ConfigureAwait(false))
    {
      var context = scope.ServiceProvider.GetRequiredService<CompanyDbContext>();
      var outbox = scope.ServiceProvider.GetRequiredService<IMessageOutbox>();
      var transaction = await context.Database.BeginTransactionAsync(CancellationToken.None).ConfigureAwait(false);
      await using (transaction.ConfigureAwait(false))
      {
        await outbox.EnqueueAsync(new ReleaseAddress(reverted, "es-MX"), CancellationToken.None).ConfigureAwait(false);
        await context.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
      }
    }

    var committed = await StartSagaAsync().ConfigureAwait(false);

    await AssertReceivedAsync(committed, "RegisterAddress").ConfigureAwait(false);
    Assert.That(_participant.Received.Of(reverted), Is.Empty);
  }

  private async Task<Guid> StartSagaAsync() =>
    await SagaStarter.StartAsync(_api.Services, DateTime.UtcNow, CancellationToken.None).ConfigureAwait(false);

  private async Task AnswerAddressAsync(Guid sagaId) =>
    await _participant.SendAsync(
        new AddressesContracts.AddressRegistered(sagaId, MessageOutcome.Succeeded, [], FakeBus.AddressId), CancellationToken.None)
      .ConfigureAwait(false);

  private async Task AssertReceivedAsync(Guid sagaId, params string[] expected) =>
    await Assert.ThatAsync(
        async () => await Task.FromResult(_participant.Received.NamesOf(sagaId)).ConfigureAwait(false),
        Is.EquivalentTo(expected).After(20).Seconds.PollEvery(50).MilliSeconds)
      .ConfigureAwait(false);
}
