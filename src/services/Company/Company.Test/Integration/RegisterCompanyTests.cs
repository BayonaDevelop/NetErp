using System.Net;
using System.Text;
using System.Text.Json;
using Commons.Messaging.Contracts;
using Commons.Messaging.Sagas;
using Company.Application.Contracts;

namespace Company.Test.Integration;

[TestFixture]
[Category("HU5")]
public sealed class RegisterCompanyTests : ApiTestBase
{
  [Test]
  [Category("CA1")]
  [Category("CA2")]
  [Category("CA3")]
  public async Task ReturnsTheThreeIdentifiersAsync()
  {
    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created), response.Body.ToString());
    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(
      response.Body.GetRawText(),
      Is.EqualTo($$"""{"id":{{companies.Single().Id}},"address_id":{{FakeBus.AddressId}},"user_id":"{{FakeBus.UserId}}"}"""));
  }

  [Test]
  [Category("FR-010")]
  public async Task IgnoresTheRoleCompanyAndStatusSentByTheCallerAsync()
  {
    var company = TestData.NewCompany();
    var user = TestData.NewUser();
    user["role_id"] = 99;
    user["company_id"] = 99;
    user["is_active"] = false;
    company["user"] = user;

    var response = await RegisterAsync(company, CancellationToken.None).ConfigureAwait(false);

    var order = Bus.Sent.OfType<RegisterUser>().Single();
    Assert.That(
      (order.RoleId, order.CompanyId, order.Email, order.PasswordHash),
      Is.EqualTo((FakeBus.AdministratorRoleId, response.Body.GetProperty("id").GetInt64(), TestData.Email,
        FakeBus.PasswordHash)));
  }

  [TestCase(MessageOutcome.Failed, HttpStatusCode.InternalServerError)]
  [TestCase(MessageOutcome.Unavailable, HttpStatusCode.ServiceUnavailable)]
  [Category("CA4")]
  public async Task AFailureOfIdentityRevertsEverythingAsync(MessageOutcome outcome, HttpStatusCode status)
  {
    Bus.AnswerWith<RegisterUser>(message => new UserRegistered(message.SagaId, outcome, [], null));

    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(status));
    Assert.That(Bus.SentNames, Does.Contain("ReleaseUser").And.Contain("ReleaseAddress"));
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  [Test]
  public async Task ADisconnectedCallerDoesNotStopTheSagaAsync()
  {
    using CancellationTokenSource caller = new();
    TaskCompletionSource<Guid> addressRequested = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Bus.AnswerWith<RegisterAddress>(order =>
    {
      addressRequested.SetResult(order.SagaId);
      return null;
    });
    using var client = Factory.CreateClient();
    using StringContent content = new(
      JsonSerializer.Serialize(TestData.NewCompany()), Encoding.UTF8, "application/json");
    var registration = client.PostAsync(BasePath, content, caller.Token);
    var sagaId = await addressRequested.Task.ConfigureAwait(false);

    await caller.CancelAsync().ConfigureAwait(false);
    Assert.That(async () => await registration.ConfigureAwait(false), Throws.InstanceOf<OperationCanceledException>());
    await Bus.AnswerAsync(
        new AddressRegistered(sagaId, MessageOutcome.Succeeded, [], FakeBus.AddressId), CancellationToken.None)
      .ConfigureAwait(false);

    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(sagas.Single().Status, Is.EqualTo(SagaStatus.Completed));
  }
}
