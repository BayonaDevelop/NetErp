using Commons.Messaging;
using Commons.Messaging.Contracts;
using Identity.Application.Contracts;
using Identity.Application.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Test.Integration;

[TestFixture]
[Category("003-company")]
public sealed class ValidateUserTests : MessageTestBase
{
  [TestCase("ADMIN")]
  [TestCase("admin")]
  public async Task AcceptsANewUserWithoutSavingItAsync(string roleName)
  {
    var answer = await ValidateAsync(roleName: roleName).ConfigureAwait(false);

    Assert.That(answer.Outcome, Is.EqualTo(MessageOutcome.Succeeded));
    Assert.That(answer.RoleId, Is.EqualTo(TestData.AdministratorRoleId));
    Assert.That(answer.PasswordHash, Is.Not.EqualTo(TestData.Password));
    var passwords = Factory.Services.CreateScope().ServiceProvider.GetRequiredService<IPasswordHashService>();
    Assert.That(passwords.Verify(answer.PasswordHash!, TestData.Password), Is.True);
    Assert.That(await CountUsersAsync().ConfigureAwait(false), Is.Zero);
  }

  [Test]
  public async Task FindsARoleByItsNameAsync()
  {
    var answer = await ValidateAsync(roleName: TestData.SellerRoleName).ConfigureAwait(false);

    Assert.That(answer.RoleId, Is.EqualTo(TestData.SellerRoleId));
  }

  [TestCase("es-MX", "Ya existe un usuario con ese correo.", "La contraseña debe incluir al menos un dígito.")]
  [TestCase("en-US", "A user with that email already exists.", "The password must include at least one digit.")]
  public async Task ReportsEveryErrorInTheLanguageOfTheMessageAsync(string language, string email, string password)
  {
    await CreateUserAsync(CancellationToken.None, companyId: TestData.OtherCompanyId).ConfigureAwait(false);

    var answer = await ValidateAsync(" ANA@empresa.mx ", "SinDigitos", language: language).ConfigureAwait(false);

    Assert.That(answer.Outcome, Is.EqualTo(MessageOutcome.Rejected));
    Assert.That(
      answer.Errors, Is.EqualTo((MessageErrorDTO[])[new("Email", email), new("Password", password)]));
    Assert.That((answer.PasswordHash, answer.RoleId), Is.EqualTo(((string?)null, (int?)null)));
  }

  [Test]
  public async Task ReportsMissingDataAsync()
  {
    var answer = await ValidateAsync(null, null).ConfigureAwait(false);

    Assert.That(answer.Errors.Select(error => error.Field), Is.EqualTo(["Email", "Password"]));
  }

  [Test]
  public async Task FailsWhenTheRoleDoesNotExistAsync()
  {
    var answer = await ValidateAsync(roleName: "OTRO").ConfigureAwait(false);

    Assert.That((answer.Outcome, answer.Errors.Count), Is.EqualTo((MessageOutcome.Failed, 0)));
  }

  [Test]
  public async Task AnswersUnavailableWithoutTheDatabaseAsync()
  {
    using var factory = new IdentityApiFactory(
      IdentityApiFactory.UnreachableConnectionString, IdentityApiFactory.TestSigningKey, "10");

    var answer = await HandleAsync<ValidateUser, UserValidated>(factory, CreateMessage()).ConfigureAwait(false);

    Assert.That(answer.Outcome, Is.EqualTo(MessageOutcome.Unavailable));
  }

  [Test]
  public void DoesNotFailWhenTheAnswerCannotBeSent()
  {
    using var factory = new IdentityApiFactory();
    factory.Sender.IsUnavailable = true;
    var dispatcher = factory.Services.GetRequiredService<MessageDispatcher>();

    Assert.That(
      async () => await dispatcher.DispatchAsync(CreateMessage(), CancellationToken.None).ConfigureAwait(false),
      Throws.Nothing);
  }

  private async Task<UserValidated> ValidateAsync(
    string? email = TestData.Email, string? password = TestData.Password, string roleName = AdministratorRole,
    string language = "es-MX") =>
    await HandleAsync<ValidateUser, UserValidated>(CreateMessage(email, password, roleName, language))
      .ConfigureAwait(false);

  private static ValidateUser CreateMessage(
    string? email = TestData.Email, string? password = TestData.Password, string roleName = AdministratorRole,
    string language = "es-MX") =>
    new(Guid.CreateVersion7(), language, email, password, roleName);
}
