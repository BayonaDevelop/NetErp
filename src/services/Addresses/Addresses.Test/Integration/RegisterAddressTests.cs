using Addresses.Application.Contracts;
using Commons.Messaging.Contracts;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("003-company")]
public sealed class RegisterAddressTests : AddressMessageTestBase
{
  [Test]
  public async Task RegistersANewAddressAsync()
  {
    var answer = await RegisterAsync(Guid.CreateVersion7(), NewAddress(NewStreet)).ConfigureAwait(false);

    Assert.That(answer.Outcome, Is.EqualTo(MessageOutcome.Succeeded));
    await AssertCountsAsync(1, 2, 1, CancellationToken.None).ConfigureAwait(false);
    var stored = await GetAsync($"/{answer.AddressId}", CancellationToken.None).ConfigureAwait(false);
    Assert.That(stored.Body.GetProperty("zip_code").GetString(), Is.EqualTo(TestData.ZipCode));
  }

  [Test]
  public async Task UsesAnIdenticalAddressAsync()
  {
    var created = await PostAsync(AddressBody(StreetBody()), CancellationToken.None).ConfigureAwait(false);

    var answer = await RegisterAsync(Guid.CreateVersion7(), NewAddress()).ConfigureAwait(false);

    Assert.That(answer.AddressId, Is.EqualTo(created.Body.GetProperty("id").GetInt64()));
    await AssertCountsAsync(1, 1, 1, CancellationToken.None).ConfigureAwait(false);
  }

  [TestCase("es-MX")]
  [TestCase("en-US")]
  public async Task ReportsTheSameErrorsAsTheEndpointAsync(string language)
  {
    var street = StreetBody();
    street["locality_id"] = 999999;
    var expected = await PostAsync(AddressBody(street), CancellationToken.None, language).ConfigureAwait(false);

    var answer = await RegisterAsync(Guid.CreateVersion7(), NewAddress(localityId: 999999), language)
      .ConfigureAwait(false);

    Assert.That((answer.Outcome, answer.AddressId), Is.EqualTo((MessageOutcome.Rejected, (long?)null)));
    Assert.That(
      answer.Errors,
      Is.EqualTo((MessageErrorDTO[])[new("Street.LocalityId", expected.FirstError("street.locality_id")!)]));
    await AssertCountsAsync(1, 1, 0, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task AMissingStreetIsRejectedAsync()
  {
    var answer = await RegisterAsync(Guid.CreateVersion7(), new AddressDataDTO(null, null, null, null, null, null, null))
      .ConfigureAwait(false);

    Assert.That(answer.Errors.Select(error => error.Field), Is.EqualTo(["Street"]));
  }

  [Test]
  public async Task ARepeatedMessageGetsTheSameAnswerAsync()
  {
    var sagaId = Guid.CreateVersion7();

    var first = await RegisterAsync(sagaId, NewAddress()).ConfigureAwait(false);
    var second = await RegisterAsync(sagaId, NewAddress()).ConfigureAwait(false);

    Assert.That((second.Outcome, second.AddressId), Is.EqualTo((first.Outcome, first.AddressId)));
    await AssertCountsAsync(1, 1, 1, CancellationToken.None).ConfigureAwait(false);
  }
}
