using System.Net;
using Addresses.Application.Contracts;
using Commons.Messaging.Contracts;
using Commons.Messaging.Sagas;
using Identity.Application.Contracts;

namespace Company.Test.Integration.Broker;

/// <summary>
/// El alta completa por el bus, con las combinaciones de la sección 7 de quickstart.md.
/// </summary>
[TestFixture(CompanyApiFactory.Wolverine, CompanyApiFactory.Wolverine)]
[TestFixture(CompanyApiFactory.MassTransit, CompanyApiFactory.MassTransit)]
[TestFixture(CompanyApiFactory.Wolverine, CompanyApiFactory.MassTransit)]
[TestFixture(CompanyApiFactory.MassTransit, CompanyApiFactory.Wolverine)]
[Category("HU5")]
public sealed class RegistrationTests(string companyProvider, string participantProvider) : BrokerTestBase
{
  private BrokerApiFactory _api = null!;
  private HttpClient _client = null!;
  private BrokerPeer _participant = null!;

  [OneTimeSetUp]
  public async Task StartApiAsync()
  {
    _participant = await BrokerPeer.StartParticipantAsync(Broker, participantProvider, CancellationToken.None)
      .ConfigureAwait(false);
    _api = new BrokerApiFactory(Broker, companyProvider);
    _client = _api.CreateClient();
  }

  [OneTimeTearDown]
  public async Task StopApiAsync()
  {
    _client.Dispose();
    await _api.DisposeAsync().ConfigureAwait(false);
    await _participant.DisposeAsync().ConfigureAwait(false);
  }

  [SetUp]
  public async Task ResetAsync()
  {
    await TestData.ResetAsync(CancellationToken.None).ConfigureAwait(false);
    var participant = _participant.Received;
    participant.AnswerWith<ValidateUser>(message => new UserValidated(
      message.SagaId, MessageOutcome.Succeeded, [], FakeBus.PasswordHash, FakeBus.AdministratorRoleId));
    participant.AnswerWith<RegisterAddress>(message =>
      new AddressRegistered(message.SagaId, MessageOutcome.Succeeded, [], FakeBus.AddressId));
    participant.AnswerWith<RegisterUser>(message =>
      new UserRegistered(message.SagaId, MessageOutcome.Succeeded, [], FakeBus.UserId));
    participant.AnswerWith<ReleaseUser>(message => new UserReleased(message.SagaId));
    participant.AnswerWith<ReleaseAddress>(message => new AddressReleased(message.SagaId));
  }

  [Test]
  public async Task RegistersTheCompanyAsync()
  {
    var response = await RegisterAsync().ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created), response.Body.ToString());
    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(companies.Single().AddressId, Is.EqualTo(FakeBus.AddressId));
  }

  [Test]
  [Category("CA4")]
  public async Task ARejectedUserRevertsTheRegistrationAsync()
  {
    _participant.Received.AnswerWith<RegisterUser>(message => new UserRegistered(
      message.SagaId, MessageOutcome.Rejected, [new MessageErrorDTO("Email", "El correo ya existe.")], null));

    var response = await RegisterAsync().ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest), response.Body.ToString());
    Assert.That(response.Errors("user.email"), Is.EqualTo(["El correo ya existe."]));
    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(companies, Is.Empty);
    await Assert.ThatAsync(
        async () => await ReadSagaStatusAsync().ConfigureAwait(false),
        Is.EqualTo(SagaStatus.Failed).After(20).Seconds.PollEvery(100).MilliSeconds)
      .ConfigureAwait(false);
  }

  private async Task<ApiResponse> RegisterAsync() =>
    await ApiTestBase.SendAsync(_client, HttpMethod.Post, string.Empty, TestData.NewCompany(), CancellationToken.None)
      .ConfigureAwait(false);

  private static async Task<string> ReadSagaStatusAsync()
  {
    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    return sagas.Single().Status;
  }
}
