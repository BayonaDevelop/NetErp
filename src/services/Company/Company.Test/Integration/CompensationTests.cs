using System.Net;
using Commons.Messaging.Contracts;
using Commons.Messaging.Sagas;
using Company.Application.Contracts;

namespace Company.Test.Integration;

[TestFixture]
[Category("HU4")]
[Category("CA4")]
public sealed class CompensationTests : ApiTestBase
{
  [Test]
  public async Task DeletesTheCompanyAndAcceptsTheSameRfcLaterAsync()
  {
    RejectTheUser();
    var rejected = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    Assert.That(rejected.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(rejected.ErrorKeys, Is.EqualTo(["user.email"]));
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
    var companyId = Bus.Sent.OfType<RegisterUser>().Single().CompanyId;
    Assert.That(Bus.Sent.OfType<ReleaseUser>().Single().CompanyId, Is.EqualTo(companyId));

    Bus.Reset();
    var accepted = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    Assert.That(accepted.Status, Is.EqualTo(HttpStatusCode.Created), accepted.Body.ToString());
  }

  [Test]
  public async Task RevertsEverythingOrNothingWhenAMessageCannotBeQueuedAsync()
  {
    Bus.Silence<RegisterUser>();
    var registration = RegisterAsync(TestData.NewCompany(), CancellationToken.None);
    var order = await WaitForAsync<RegisterUser>().ConfigureAwait(false);
    Bus.FailToSend<ReleaseAddress>();
    UserRegistered answer = new(order.SagaId, MessageOutcome.Failed, [], null);

    Assert.That(async () => await Bus.AnswerAsync(answer, CancellationToken.None).ConfigureAwait(false), Throws.Exception);

    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(companies, Has.Count.EqualTo(1), "la empresa se borra solo con la saga y sus mensajes");
    Assert.That(sagas.Single().Status, Is.EqualTo(SagaStatus.Running));
    Assert.That(Bus.Sent.OfType<ReleaseUser>(), Is.Empty);
    await registration.ConfigureAwait(false);
  }

  [Test]
  [Category("FR-012")]
  public async Task AnswersWithoutWaitingForTheParticipantsToRevertAsync()
  {
    RejectTheUser();
    Bus.Silence<ReleaseUser>();
    Bus.Silence<ReleaseAddress>();

    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(sagas.Single().Status, Is.EqualTo(SagaStatus.Compensating));
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  [TestCase(true, SagaStatus.Completed, "CompanyId AddressId UserId")]
  [TestCase(false, SagaStatus.Failed, "CompanyId AddressId")]
  public async Task KeepsOnlyIdentifiersAtTheEndAsync(bool succeeds, string status, string properties)
  {
    if (!succeeds)
    {
      RejectTheUser();
    }

    await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(sagas.Single().Status, Is.EqualTo(status));
    Assert.That(TestData.DataProperties(sagas.Single()), Is.EquivalentTo(properties.Split(' ')));
  }

  private void RejectTheUser() =>
    Bus.AnswerWith<RegisterUser>(message =>
      new UserRegistered(message.SagaId, MessageOutcome.Rejected, [new("Email", "Ya existe.")], null));

  private async Task<TMessage> WaitForAsync<TMessage>() where TMessage : ISagaMessage
  {
    while (!Bus.Sent.OfType<TMessage>().Any())
    {
      await Task.Delay(10, CancellationToken.None).ConfigureAwait(false);
    }

    return Bus.Sent.OfType<TMessage>().First();
  }
}
