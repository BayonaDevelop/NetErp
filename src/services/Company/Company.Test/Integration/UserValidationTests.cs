using System.Net;
using Commons.Messaging.Contracts;
using Commons.Messaging.Sagas;
using Company.Application.Contracts;

namespace Company.Test.Integration;

[TestFixture]
[Category("HU2")]
public sealed class UserValidationTests : ApiTestBase
{
  [Test]
  public async Task ReportsTheErrorsOfTheCompanyAndTheUserTogetherAsync()
  {
    Bus.AnswerWith<ValidateUser>(message => new UserValidated(
      message.SagaId, MessageOutcome.Rejected, [new("Email", "correo"), new("Password", "contraseña")], null, null));
    var company = TestData.NewCompany();
    company["legal_name"] = null;

    var response = await RegisterAsync(company, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EquivalentTo(["legal_name", "user.email", "user.password"]));
    Assert.That(response.Errors("user.email"), Is.EqualTo(["correo"]));
    Assert.That(Bus.SentNames, Is.EqualTo(["ValidateUser"]));
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  [TestCase(null, "es-MX")]
  [TestCase("en-US", "en-US")]
  [Category("FR-017")]
  public async Task AsksForTheAdministratorRoleInTheLanguageOfTheRequestAsync(string? language, string expected)
  {
    await RegisterAsync(TestData.NewCompany(), CancellationToken.None, language).ConfigureAwait(false);

    var message = Bus.Sent.OfType<ValidateUser>().Single();
    Assert.That(
      (message.Language, message.Email, message.Password, message.RoleName),
      Is.EqualTo((expected, TestData.Email, TestData.Password, "ADMIN")));
  }

  [Test]
  [Category("FR-019")]
  public async Task IsUnavailableWhenIdentityDoesNotAnswerAsync()
  {
    Bus.Silence<ValidateUser>();

    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.ServiceUnavailable, "Servicio no disponible");
  }

  [Test]
  [Category("FR-019")]
  public async Task IsUnavailableWhenTheBusDoesNotAcceptTheMessageAsync()
  {
    Bus.FailToSend<ValidateUser>();

    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.ServiceUnavailable, "Servicio no disponible");
  }

  [TestCase(MessageOutcome.Failed, HttpStatusCode.InternalServerError)]
  [TestCase(MessageOutcome.Unavailable, HttpStatusCode.ServiceUnavailable)]
  public async Task AFailureOfIdentityIsNotAValidationErrorAsync(MessageOutcome outcome, HttpStatusCode status)
  {
    Bus.AnswerWith<ValidateUser>(message => new UserValidated(message.SagaId, outcome, [], null, null));

    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(status));
    Assert.That(response.ErrorKeys, Is.Empty);
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  [Test]
  public async Task ThePasswordIsNeverStoredAsync()
  {
    Bus.Silence<RegisterAddress>();

    await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(sagas.Single().Status, Is.EqualTo(SagaStatus.Running));
    Assert.That(sagas.Single().Data, Does.Contain(FakeBus.PasswordHash).And.Not.Contain(TestData.Password));
    var stored = Bus.Sent.Where(message => message is not ValidateUser).Select(message => message.ToString());
    Assert.That(stored, Is.Not.Empty.And.None.Contains(TestData.Password));
  }
}
