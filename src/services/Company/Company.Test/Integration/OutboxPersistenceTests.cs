using Commons.Messaging;
using Commons.Messaging.Contracts;
using Commons.Messaging.Sagas;
using Company.Application.Contracts;
using Company.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Company.Test.Integration;

/// <summary>
/// El outbox de cada librería, sin bus: un mensaje sale solo si se confirma la transacción que lo guarda.
/// </summary>
[TestFixture(CompanyApiFactory.Wolverine)]
[TestFixture(CompanyApiFactory.MassTransit)]
[Category("CA4")]
public sealed class OutboxPersistenceTests(string provider)
{
  private CompanyApiFactory _factory = null!;
  private SentMessagesReader _sent = null!;

  [OneTimeSetUp]
  public void StartApi()
  {
    _factory = new CompanyApiFactory(provider) { UsesRealOutbox = true };
    _factory.CreateClient().Dispose();
  }

  [OneTimeTearDown]
  public void StopApi() => _factory.Dispose();

  [SetUp]
  public async Task ResetAsync()
  {
    _factory.Bus.Reset();
    await TestData.ResetAsync(CancellationToken.None).ConfigureAwait(false);
    _sent = new SentMessagesReader();
  }

  [TearDown]
  public void StopReading() => _sent.Dispose();

  [Test]
  public async Task EachTransitionIsSavedWithItsMessagesAsync()
  {
    var sagaId = await StartSagaAsync().ConfigureAwait(false);
    await AnswerAddressAsync(sagaId).ConfigureAwait(false);

    await AssertSentAsync("RegisterAddress", "RegisterUser").ConfigureAwait(false);
    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(companies, Has.Count.EqualTo(1));

    await _factory.Bus.AnswerAsync(
        new UserRegistered(sagaId, MessageOutcome.Failed, [], null), CancellationToken.None)
      .ConfigureAwait(false);

    await AssertSentAsync("RegisterAddress", "RegisterUser", "ReleaseUser", "ReleaseAddress").ConfigureAwait(false);
    companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(companies, Is.Empty);
  }

  [Test]
  public async Task ARepeatedRfcAllowsAnotherTransitionInTheSameHandlerAsync()
  {
    await AnswerAddressAsync(await StartSagaAsync().ConfigureAwait(false)).ConfigureAwait(false);
    var repeated = await StartSagaAsync().ConfigureAwait(false);

    await AnswerAddressAsync(repeated).ConfigureAwait(false);

    await AssertSentAsync("RegisterAddress", "RegisterUser", "RegisterAddress", "ReleaseUser", "ReleaseAddress")
      .ConfigureAwait(false);
    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(sagas.Single(saga => saga.Id == repeated).Status, Is.EqualTo(SagaStatus.Compensating));
  }

  [Test]
  public async Task ARevertedTransactionSendsNothingAsync()
  {
    var scope = _factory.Services.CreateAsyncScope();
    await using (scope.ConfigureAwait(false))
    {
      var context = scope.ServiceProvider.GetRequiredService<CompanyDbContext>();
      var outbox = scope.ServiceProvider.GetRequiredService<IMessageOutbox>();
      var transaction = await context.Database.BeginTransactionAsync(CancellationToken.None).ConfigureAwait(false);
      await using (transaction.ConfigureAwait(false))
      {
        await outbox.EnqueueAsync(new ReleaseAddress(Guid.CreateVersion7(), "es-MX"), CancellationToken.None)
          .ConfigureAwait(false);
        await context.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
      }
    }

    await StartSagaAsync().ConfigureAwait(false);

    await AssertSentAsync("RegisterAddress").ConfigureAwait(false);
  }

  private async Task<Guid> StartSagaAsync() =>
    await SagaStarter.StartAsync(_factory.Services, _factory.Clock.GetUtcNow().UtcDateTime, CancellationToken.None)
      .ConfigureAwait(false);

  private async Task AnswerAddressAsync(Guid sagaId) =>
    await _factory.Bus.AnswerAsync(
        new AddressRegistered(sagaId, MessageOutcome.Succeeded, [], FakeBus.AddressId), CancellationToken.None)
      .ConfigureAwait(false);

  /// <summary>
  /// Wolverine envía en segundo plano, sin orden entre colas: se espera a que salga lo último.
  /// </summary>
  private async Task AssertSentAsync(params string[] expected) =>
    await Assert.ThatAsync(
        async () => await _sent.ReadAsync(CancellationToken.None).ConfigureAwait(false),
        Is.EquivalentTo(expected).After(3).Seconds.PollEvery(50).MilliSeconds)
      .ConfigureAwait(false);
}
