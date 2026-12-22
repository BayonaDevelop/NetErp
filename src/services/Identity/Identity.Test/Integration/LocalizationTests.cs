using System.Collections;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Resources;
using Commons.I18n;
using Identity.Application.Resources;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class LocalizationTests : ApiTestBase
{
  private static readonly TestCaseData[] MessageClasses =
  [
    new TestCaseData(typeof(CommonMessages), CommonMessages.Resources).SetArgDisplayNames(nameof(CommonMessages)),
    new TestCaseData(typeof(IdentityMessages), IdentityMessages.Resources).SetArgDisplayNames(nameof(IdentityMessages))
  ];

  [TestCaseSource(nameof(MessageClasses))]
  public void EveryMessageExistsInBothLanguages(Type messages, ResourceManager resources)
  {
    List<string> keys =
    [
      .. messages
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.IsLiteral)
        .Select(field => field.Name)
    ];

    Assert.Multiple(() =>
    {
      Assert.That(ReadKeys(resources, CultureInfo.InvariantCulture), Is.EquivalentTo(keys), "es-MX");
      Assert.That(ReadKeys(resources, CultureInfo.GetCultureInfo("en-US")), Is.EquivalentTo(keys), "en-US");
    });
  }

  [TestCase(null, "Error de validación", "El correo no tiene un formato válido.")]
  [TestCase("en-US", "Validation error", "The email format is not valid.")]
  public async Task ValidationErrorUsesTheRequestedLanguageAsync(string? language, string title, string message)
  {
    var response = await PostAsync("/login", TestData.Credentials("sin-arroba"), CancellationToken.None, language: language)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.Title, Is.EqualTo(title));
    Assert.That(response.Errors("email"), Is.EqualTo([message]));
  }

  [TestCase(null, "No autorizado", "El correo, la contraseña o la empresa no son válidos.")]
  [TestCase("en-US", "Unauthorized", "The email, password or company are not valid.")]
  public async Task UnauthorizedUsesTheRequestedLanguageAsync(string? language, string title, string detail)
  {
    var response = await PostAsync("/login", TestData.Credentials(), CancellationToken.None, language: language)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    Assert.That(response.Title, Is.EqualTo(title));
    Assert.That(response.Detail, Is.EqualTo(detail));
  }

  [TestCase(null, "No encontrado", "No se encontró el usuario solicitado.")]
  [TestCase("en-US", "Not found", "The requested user was not found.")]
  public async Task NotFoundUsesTheRequestedLanguageAsync(string? language, string title, string detail)
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync("/users/0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70", CancellationToken.None, token, language: language)
      .ConfigureAwait(false);

    Assert.That(response.Title, Is.EqualTo(title));
    Assert.That(response.Detail, Is.EqualTo(detail));
  }

  [TestCase(null, "Demasiados intentos")]
  [TestCase("en-US", "Too many attempts")]
  public async Task TooManyRequestsUsesTheRequestedLanguageAsync(string? language, string title)
  {
    for (var attempt = 0; attempt < 3; attempt++)
    {
      await PostAsync("/login", TestData.Credentials(), CancellationToken.None).ConfigureAwait(false);
    }

    var response = await PostAsync("/login", TestData.Credentials(), CancellationToken.None, language: language)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    Assert.That(response.Title, Is.EqualTo(title));
  }

  private static IEnumerable<string> ReadKeys(ResourceManager resources, CultureInfo culture) =>
    resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
      .Cast<DictionaryEntry>()
      .Select(entry => (string)entry.Key);
}
