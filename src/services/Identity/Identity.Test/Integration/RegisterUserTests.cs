using System.Net;
using Commons.Messaging.Contracts;
using Identity.Application.Contracts;

namespace Identity.Test.Integration;

[TestFixture]
[Category("003-company")]
public sealed class RegisterUserTests : MessageTestBase
{
  private Guid _sagaId;

  [SetUp]
  public void StartSaga() => _sagaId = Guid.CreateVersion7();

  [Test]
  public async Task CreatesAnActiveUserThatCanLogInAsync()
  {
    var validated = await HandleAsync<ValidateUser, UserValidated>(
        new ValidateUser(_sagaId, "es-MX", TestData.Email, TestData.Password, AdministratorRole))
      .ConfigureAwait(false);

    var answer = await RegisterAsync(validated.PasswordHash!, validated.RoleId!.Value).ConfigureAwait(false);

    Assert.That(answer.Outcome, Is.EqualTo(MessageOutcome.Succeeded));
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    var users = await GetAsync($"/users?company_id={TestData.CompanyId}", CancellationToken.None, tokens.AccessToken)
      .ConfigureAwait(false);
    var user = users.Body.EnumerateArray().Single();
    Assert.That(user.GetProperty("id").GetGuid(), Is.EqualTo(answer.UserId));
    Assert.That(user.GetProperty("is_active").GetBoolean(), Is.True);
    Assert.That(user.GetProperty("role").GetProperty("id").GetInt32(), Is.EqualTo(TestData.AdministratorRoleId));
  }

  [Test]
  public async Task RejectsAnEmailRegisteredAfterItsValidationAsync()
  {
    await CreateUserAsync(CancellationToken.None, companyId: TestData.OtherCompanyId).ConfigureAwait(false);

    var answer = await RegisterAsync(language: "en-US").ConfigureAwait(false);

    Assert.That(answer.Outcome, Is.EqualTo(MessageOutcome.Rejected));
    Assert.That(
      answer.Errors, Is.EqualTo((MessageErrorDTO[])[new("Email", "A user with that email already exists.")]));
  }

  [Test]
  public async Task ARepeatedMessageGetsTheSameAnswerAsync()
  {
    var first = await RegisterAsync().ConfigureAwait(false);
    var second = await RegisterAsync().ConfigureAwait(false);

    Assert.That((second.Outcome, second.UserId), Is.EqualTo((first.Outcome, first.UserId)));
    Assert.That(await CountUsersAsync().ConfigureAwait(false), Is.EqualTo(1));
  }

  [Test]
  public async Task ReleasesOnlyTheUserOfTheSagaAsync()
  {
    await CreateUserAsync(CancellationToken.None, TestData.OtherEmail).ConfigureAwait(false);
    await RegisterAsync().ConfigureAwait(false);

    await ReleaseAsync(TestData.CompanyId).ConfigureAwait(false);
    await ReleaseAsync(TestData.CompanyId).ConfigureAwait(false);

    Assert.That(await CountUsersAsync().ConfigureAwait(false), Is.EqualTo(1));
    var created = await PostAsync("/users", TestData.NewUser(), CancellationToken.None).ConfigureAwait(false);
    Assert.That(created.Status, Is.EqualTo(HttpStatusCode.Created), "el correo queda disponible");
  }

  [TestCase(TestData.OtherCompanyId)]
  [TestCase(null)]
  public async Task KeepsAUserOfAnotherCompanyAsync(long? companyId)
  {
    await RegisterAsync().ConfigureAwait(false);

    await ReleaseAsync(companyId).ConfigureAwait(false);

    Assert.That(await CountUsersAsync().ConfigureAwait(false), Is.EqualTo(1));
  }

  [Test]
  public async Task RejectsARegistrationThatArrivesAfterItsReleaseAsync()
  {
    await ReleaseAsync(TestData.CompanyId).ConfigureAwait(false);

    var answer = await RegisterAsync().ConfigureAwait(false);

    Assert.That((answer.Outcome, answer.UserId), Is.EqualTo((MessageOutcome.Failed, (Guid?)null)));
    Assert.That(await CountUsersAsync().ConfigureAwait(false), Is.Zero);
  }

  private async Task<UserRegistered> RegisterAsync(
    string passwordHash = "hash", int roleId = TestData.AdministratorRoleId, string language = "es-MX") =>
    await HandleAsync<RegisterUser, UserRegistered>(
        new RegisterUser(_sagaId, language, TestData.CompanyId, TestData.Email, passwordHash, roleId))
      .ConfigureAwait(false);

  private async Task ReleaseAsync(long? companyId) =>
    await HandleAsync<ReleaseUser, UserReleased>(new ReleaseUser(_sagaId, "es-MX", companyId)).ConfigureAwait(false);
}
