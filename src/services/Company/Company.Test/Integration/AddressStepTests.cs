using System.Net;
using Commons.Messaging.Contracts;
using Commons.Messaging.Sagas;
using Company.Application.Contracts;

namespace Company.Test.Integration;

[TestFixture]
[Category("HU3")]
public sealed class AddressStepTests : ApiTestBase
{
  [Test]
  public async Task SendsTheAddressOfTheRequestAsync()
  {
    await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    Assert.That(
      Bus.Sent.OfType<RegisterAddress>().Single().Address,
      Is.EqualTo(new AddressDataDTO(
        "44160", null, "123", null, new AddressStreetDataDTO(TestData.StreetName, "Americana", 1, 35), null, null)));
  }

  [Test]
  public async Task ARejectedAddressIsReportedInItsSectionWithoutSavingTheCompanyAsync()
  {
    Bus.AnswerWith<RegisterAddress>(message => new AddressRegistered(
      message.SagaId, MessageOutcome.Rejected, [new("Street.LocalityId", "La localidad no existe.")], null));

    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo(["address.street.locality_id"]));
    Assert.That(
      Bus.SentNames, Is.EqualTo(["ValidateUser", "RegisterAddress", "ReleaseUser", "ReleaseAddress"]));
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(sagas.Single().Status, Is.EqualTo(SagaStatus.Failed));
  }

  [Test]
  [Category("FR-019")]
  public async Task IsUnavailableWhenAddressesDoesNotAnswerAsync()
  {
    Bus.Silence<RegisterAddress>();

    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.ServiceUnavailable, "Servicio no disponible");
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }
}
