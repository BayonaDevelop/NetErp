using System.Globalization;
using Identity.Application.Resources;
using Identity.Application.Roles;
using Identity.Application.Users;

namespace Identity.Test.Unit;

[TestFixture]
public sealed class CreateUserValidatorTests
{
  private const string EmailDomain = "@empresa.mx";

  private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-MX");

  private static readonly CreateUserDTO ValidUser = new()
  {
    Email = $"ana{EmailDomain}",
    Password = "Secreta123",
    CompanyId = 1,
    RoleId = 2
  };

  [SetUp]
  public void UseDefaultLanguage() => CultureInfo.CurrentUICulture = Spanish;

  [Test]
  public async Task AcceptsAValidUserAsync()
  {
    var errors = await ValidateAsync(ValidUser).ConfigureAwait(false);

    Assert.That(errors, Is.Empty);
  }

  [TestCase(8)]
  [TestCase(128)]
  [Category("FR-004")]
  public async Task AcceptsPasswordsAtTheLengthLimitsAsync(int length)
  {
    var errors = await ValidateAsync(ValidUser with { Password = CreatePassword(length) }).ConfigureAwait(false);

    Assert.That(errors, Is.Empty);
  }

  [TestCase(7)]
  [TestCase(129)]
  [Category("FR-004")]
  public async Task RejectsPasswordsOutsideTheLengthLimitsAsync(int length)
  {
    var errors = await ValidateAsync(ValidUser with { Password = CreatePassword(length) }).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("Password", Message(IdentityMessages.PasswordLength))]));
  }

  [TestCase(null, IdentityMessages.PasswordRequired)]
  [TestCase("", IdentityMessages.PasswordRequired)]
  [TestCase("secreta123", IdentityMessages.PasswordUppercase)]
  [TestCase("SECRETA123", IdentityMessages.PasswordLowercase)]
  [TestCase("SecretaSinDigito", IdentityMessages.PasswordDigit)]
  [Category("FR-004")]
  public async Task ReportsOnlyTheBrokenPasswordRuleAsync(string? password, string messageKey)
  {
    var errors = await ValidateAsync(ValidUser with { Password = password }).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("Password", Message(messageKey))]));
  }

  [Test]
  [Category("FR-004")]
  public async Task ReportsEveryBrokenPasswordRuleAsync()
  {
    var errors = await ValidateAsync(ValidUser with { Password = "abc" }).ConfigureAwait(false);

    Assert.That(errors, Is.EquivalentTo(
    [
      ("Password", Message(IdentityMessages.PasswordLength)),
      ("Password", Message(IdentityMessages.PasswordUppercase)),
      ("Password", Message(IdentityMessages.PasswordDigit))
    ]));
  }

  [TestCase(null, IdentityMessages.EmailRequired)]
  [TestCase("", IdentityMessages.EmailRequired)]
  [TestCase("   ", IdentityMessages.EmailRequired)]
  [TestCase("sin-arroba", IdentityMessages.EmailInvalid)]
  public async Task RejectsMissingOrInvalidEmailsAsync(string? email, string messageKey)
  {
    var errors = await ValidateAsync(ValidUser with { Email = email }).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("Email", Message(messageKey))]));
  }

  [Test]
  public async Task AcceptsAnEmailOf256CharactersOnceTrimmedAsync()
  {
    var errors = await ValidateAsync(ValidUser with { Email = $"  {CreateEmail(256)} " }).ConfigureAwait(false);

    Assert.That(errors, Is.Empty);
  }

  [Test]
  public async Task RejectsAnEmailOf257CharactersAsync()
  {
    var errors = await ValidateAsync(ValidUser with { Email = CreateEmail(257) }).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("Email", Message(IdentityMessages.EmailTooLong))]));
  }

  [Test]
  [Category("FR-003")]
  public async Task RejectsARepeatedEmailTogetherWithOtherErrorsAsync()
  {
    var errors = await ValidateAsync(ValidUser with { CompanyId = 0 }, emailExists: true).ConfigureAwait(false);

    Assert.That(errors, Is.EquivalentTo(
    [
      ("Email", Message(IdentityMessages.EmailAlreadyExists)),
      ("CompanyId", Message(IdentityMessages.CompanyIdNotPositive))
    ]));
  }

  [TestCase(null, IdentityMessages.CompanyIdRequired)]
  [TestCase(0L, IdentityMessages.CompanyIdNotPositive)]
  [TestCase(-1L, IdentityMessages.CompanyIdNotPositive)]
  public async Task RejectsMissingOrNonPositiveCompaniesAsync(long? companyId, string messageKey)
  {
    var errors = await ValidateAsync(ValidUser with { CompanyId = companyId }).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("CompanyId", Message(messageKey))]));
  }

  [TestCase(null, IdentityMessages.RoleIdRequired)]
  [TestCase(999, IdentityMessages.RoleNotFound)]
  [Category("FR-005")]
  public async Task RejectsMissingOrUnknownRolesAsync(int? roleId, string messageKey)
  {
    var errors = await ValidateAsync(ValidUser with { RoleId = roleId }, roleExists: false).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("RoleId", Message(messageKey))]));
  }

  private static async Task<List<(string Property, string Message)>> ValidateAsync(
    CreateUserDTO user, bool roleExists = true, bool emailExists = false)
  {
    var mediator = new StubMediator(query => query switch
    {
      RoleExistsQuery => roleExists,
      EmailExistsQuery => emailExists,
      _ => throw new InvalidOperationException()
    });
    var validator = new CreateUserValidator(mediator, TestLocalizer.Create());
    var result = await validator.ValidateAsync(user, CancellationToken.None).ConfigureAwait(false);
    return [.. result.Errors.Select(error => (error.PropertyName, error.ErrorMessage))];
  }

  private static string CreatePassword(int length) => $"Aa1{new string('x', length - 3)}";

  private static string CreateEmail(int length) => $"{new string('a', length - EmailDomain.Length)}{EmailDomain}";

  private static string Message(string key) => IdentityMessages.Resources.GetString(key, Spanish)!;
}
