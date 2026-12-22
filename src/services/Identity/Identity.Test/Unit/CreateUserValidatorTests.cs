using System.Globalization;
using Identity.Application.Resources;
using Identity.Application.Roles;
using Identity.Application.Users;

namespace Identity.Test.Unit;

[TestFixture]
public sealed class CreateUserValidatorTests
{
  private static readonly CreateUserDTO ValidUser = new()
  {
    Email = "ana@empresa.mx",
    Password = "Secreta123",
    CompanyId = 1,
    RoleId = 2
  };

  [SetUp]
  public void UseDefaultLanguage() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-MX");

  [Test]
  public async Task ValidUserHasNoErrorsAsync()
  {
    var errors = await ValidateAsync(ValidUser).ConfigureAwait(false);

    Assert.That(errors, Is.Empty);
  }

  [TestCase("secreta", IdentityMessages.PasswordLength)]
  [TestCase("secreta123", IdentityMessages.PasswordUppercase)]
  [TestCase("SECRETA123", IdentityMessages.PasswordLowercase)]
  [TestCase("SecretaSinDigito", IdentityMessages.PasswordDigit)]
  public async Task PasswordReportsTheBrokenRuleAsync(string password, string messageKey)
  {
    var errors = await ValidateAsync(ValidUser with { Password = password }).ConfigureAwait(false);

    Assert.That(errors, Does.Contain(("Password", Message(messageKey))));
  }

  [Test]
  public async Task PasswordLongerThan128IsRejectedAsync()
  {
    var errors = await ValidateAsync(ValidUser with { Password = $"Aa1{new string('x', 126)}" })
      .ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("Password", Message(IdentityMessages.PasswordLength))]));
  }

  [Test]
  public async Task EachBrokenPasswordRuleIsOneErrorAsync()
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
  [TestCase("sin-arroba", IdentityMessages.EmailInvalid)]
  public async Task EmailMustBeValidAsync(string? email, string messageKey)
  {
    var errors = await ValidateAsync(ValidUser with { Email = email }).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("Email", Message(messageKey))]));
  }

  [Test]
  public async Task EmailLongerThan256IsRejectedAsync()
  {
    var errors = await ValidateAsync(ValidUser with { Email = $"{new string('a', 250)}@empresa.mx" })
      .ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("Email", Message(IdentityMessages.EmailTooLong))]));
  }

  [TestCase(null, IdentityMessages.CompanyIdRequired)]
  [TestCase(0L, IdentityMessages.CompanyIdNotPositive)]
  [TestCase(-1L, IdentityMessages.CompanyIdNotPositive)]
  public async Task CompanyIdMustBePositiveAsync(long? companyId, string messageKey)
  {
    var errors = await ValidateAsync(ValidUser with { CompanyId = companyId }).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("CompanyId", Message(messageKey))]));
  }

  [Test]
  public async Task RoleIdIsRequiredAsync()
  {
    var errors = await ValidateAsync(ValidUser with { RoleId = null }).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("RoleId", Message(IdentityMessages.RoleIdRequired))]));
  }

  [Test]
  public async Task RoleMustExistAsync()
  {
    var errors = await ValidateAsync(ValidUser, roleExists: false).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("RoleId", Message(IdentityMessages.RoleNotFound))]));
  }

  [Test]
  public async Task EmailMustBeUniqueAsync()
  {
    var errors = await ValidateAsync(ValidUser, emailExists: true).ConfigureAwait(false);

    Assert.That(errors, Is.EqualTo([("Email", Message(IdentityMessages.EmailAlreadyExists))]));
  }

  [Test]
  public async Task RepeatedEmailIsReportedEvenWithAnInvalidCompanyAsync()
  {
    var errors = await ValidateAsync(ValidUser with { CompanyId = 0 }, emailExists: true).ConfigureAwait(false);

    Assert.That(errors, Is.EquivalentTo(
    [
      ("Email", Message(IdentityMessages.EmailAlreadyExists)),
      ("CompanyId", Message(IdentityMessages.CompanyIdNotPositive))
    ]));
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

  private static string Message(string key) => IdentityMessages.Resources.GetString(key, CultureInfo.GetCultureInfo("es-MX"))!;
}
