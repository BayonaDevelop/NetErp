using System.Net;
using Commons.Messaging.Contracts;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("003-company")]
public sealed class ReleaseAddressTests : AddressMessageTestBase
{
  private Guid _sagaId;

  [SetUp]
  public void StartSaga() => _sagaId = Guid.CreateVersion7();

  [Test]
  public async Task DeletesTheAddressButKeepsItsSettlementAndStreetAsync()
  {
    await RegisterAsync(_sagaId, NewAddress(NewStreet)).ConfigureAwait(false);

    await ReleaseAsync(_sagaId).ConfigureAwait(false);
    await ReleaseAsync(_sagaId).ConfigureAwait(false);

    await AssertCountsAsync(1, 2, 0, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task KeepsAnAddressThatAlreadyExistedAsync()
  {
    await PostAsync(AddressBody(StreetBody()), CancellationToken.None).ConfigureAwait(false);
    await RegisterAsync(_sagaId, NewAddress()).ConfigureAwait(false);

    await ReleaseAsync(_sagaId).ConfigureAwait(false);

    await AssertCountsAsync(1, 1, 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task KeepsAnAddressUsedByAnotherSagaAsync()
  {
    var first = await RegisterAsync(_sagaId, NewAddress()).ConfigureAwait(false);
    var second = await RegisterAsync(Guid.CreateVersion7(), NewAddress()).ConfigureAwait(false);
    Assert.That(second.AddressId, Is.EqualTo(first.AddressId));

    await ReleaseAsync(_sagaId).ConfigureAwait(false);

    await AssertCountsAsync(1, 1, 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task RejectsARegistrationThatArrivesAfterItsReleaseAsync()
  {
    await ReleaseAsync(_sagaId).ConfigureAwait(false);

    var answer = await RegisterAsync(_sagaId, NewAddress()).ConfigureAwait(false);

    Assert.That((answer.Outcome, answer.AddressId), Is.EqualTo((MessageOutcome.Failed, (long?)null)));
    await AssertCountsAsync(1, 1, 0, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task ASimultaneousRegistrationNeverKeepsADeletedAddressAsync()
  {
    for (var round = 0; round < 5; round++)
    {
      var releasedSaga = Guid.CreateVersion7();
      var otherSaga = Guid.CreateVersion7();
      await RegisterAsync(releasedSaga, NewAddress()).ConfigureAwait(false);

      var registration = RegisterAsync(otherSaga, NewAddress());
      await Task.WhenAll(ReleaseAsync(releasedSaga), registration).ConfigureAwait(false);
      var answer = await registration.ConfigureAwait(false);

      Assert.That(answer.Outcome, Is.EqualTo(MessageOutcome.Succeeded));
      var stored = await GetAsync($"/{answer.AddressId}", CancellationToken.None).ConfigureAwait(false);
      Assert.That(stored.Status, Is.EqualTo(HttpStatusCode.OK), $"ronda {round}");
      await ReleaseAsync(otherSaga).ConfigureAwait(false);
    }
  }
}
