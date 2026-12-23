using System.Collections;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Resources;
using Commons.I18n;
using Identity.Application.Resources;

namespace Identity.Test.Integration;

[TestFixture]
[Category("FR-022")]
[Category("SC-008")]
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
    string[] keys =
    [
      .. messages.GetFields(BindingFlags.Public | BindingFlags.Static)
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
  [TestCase("es-MX", "Error de validación", "El correo no tiene un formato válido.")]
  [TestCase("fr-FR", "Error de validación", "El correo no tiene un formato válido.")]
  [TestCase("en-US", "Validation error", "The email format is not valid.")]
  public async Task ValidationErrorsAreTranslatedAsync(string? language, string title, string message)
  {
    var response = await PostAsync(
        "/login", TestData.Credentials("sin-arroba"), CancellationToken.None, language: language)
      .ConfigureAwait(false);

    Assert.That(response.Title, Is.EqualTo(title));
    Assert.That(response.Errors("email"), Is.EqualTo([message]));
  }

  [TestCase(null, "No autorizado", "El correo, la contraseña o la empresa no son válidos.")]
  [TestCase("en-US", "Unauthorized", "The email, password or company are not valid.")]
  public async Task RejectedCredentialsAreTranslatedAsync(string? language, string title, string detail)
  {
    var response = await PostAsync("/login", TestData.Credentials(), CancellationToken.None, language: language)
      .ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.Unauthorized, title, detail);
  }

  [TestCase(null, "No autorizado")]
  [TestCase("en-US", "Unauthorized")]
  public async Task AMissingTokenIsTranslatedAsync(string? language, string title)
  {
    var response = await GetAsync("/roles", CancellationToken.None, language: language).ConfigureAwait(false);

    Assert.That(response.Title, Is.EqualTo(title));
  }

  [TestCase(null, "No encontrado", "No se encontró el usuario solicitado.")]
  [TestCase("en-US", "Not found", "The requested user was not found.")]
  public async Task AnUnknownUserIsTranslatedAsync(string? language, string title, string detail)
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync(
        $"/users/{Guid.CreateVersion7()}", CancellationToken.None, token, language: language)
      .ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.NotFound, title, detail);
  }

  [TestCase(null, "Demasiados intentos", "bloqueada")]
  [TestCase("en-US", "Too many attempts", "locked")]
  public async Task ALockedAccountIsTranslatedAsync(string? language, string title, string detail)
  {
    for (var failure = 0; failure < 3; failure++)
    {
      await PostAsync("/login", TestData.Credentials(), CancellationToken.None).ConfigureAwait(false);
    }

    var response = await PostAsync("/login", TestData.Credentials(), CancellationToken.None, language: language)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    Assert.That(response.Title, Is.EqualTo(title));
    Assert.That(response.Detail, Does.Contain(detail));
  }

  private static void AssertProblem(ApiResponse response, HttpStatusCode status, string title, string detail) =>
    Assert.That((response.Status, response.Title, response.Detail), Is.EqualTo((status, title, detail)));

  private static IEnumerable<string> ReadKeys(ResourceManager resources, CultureInfo culture) =>
    resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
      .Cast<DictionaryEntry>()
      .Select(entry => (string)entry.Key);
}
