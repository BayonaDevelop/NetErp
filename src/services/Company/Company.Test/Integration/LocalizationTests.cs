using System.Collections;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Resources;
using Commons.I18n;
using Commons.Messaging.Contracts;
using Company.Application.Contracts;
using Company.Application.Resources;

namespace Company.Test.Integration;

[TestFixture]
[Category("FR-017")]
[Category("SC-007")]
public sealed class LocalizationTests : ApiTestBase
{
  private static readonly TestCaseData[] MessageClasses =
  [
    new TestCaseData(typeof(CommonMessages), CommonMessages.Resources).SetArgDisplayNames(nameof(CommonMessages)),
    new TestCaseData(typeof(CompanyMessages), CompanyMessages.Resources).SetArgDisplayNames(nameof(CompanyMessages))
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

  [TestCase(null, "Error de validación", "El RFC no tiene un formato válido.")]
  [TestCase("fr-FR", "Error de validación", "El RFC no tiene un formato válido.")]
  [TestCase("en-US", "Validation error", "The RFC format is not valid.")]
  public async Task ValidationErrorsAreTranslatedAsync(string? language, string title, string message)
  {
    var response = await RegisterAsync(TestData.NewCompany("123"), CancellationToken.None, language)
      .ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.BadRequest, title);
    Assert.That(response.Errors("rfc"), Is.EqualTo([message]));
  }

  [TestCase(null, "Ya existe una empresa con ese RFC.")]
  [TestCase("en-US", "A company with that RFC already exists.")]
  public async Task ACompanySavedWhileRegisteringIsReportedInTheLanguageOfTheRequestAsync(
    string? language, string message)
  {
    Bus.AnswerWith<RegisterAddress>(order =>
    {
      SaveSameRfc();
      return new AddressRegistered(order.SagaId, MessageOutcome.Succeeded, [], FakeBus.AddressId);
    });

    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None, language).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest), response.Body.ToString());
    Assert.That(response.Errors("rfc"), Is.EqualTo([message]));
  }

  [TestCase(null, "Servicio no disponible")]
  [TestCase("en-US", "Service unavailable")]
  public async Task AnUnavailableServiceIsTranslatedAsync(string? language, string title)
  {
    Bus.FailToSend<ValidateUser>();

    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None, language).ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.ServiceUnavailable, title);
  }

  private static void SaveSameRfc()
  {
    using var context = SqlServerFixture.CreateContext();
    context.Companies.Add(new() { Rfc = TestData.LegalEntityRfc, LegalName = TestData.LegalName });
    context.SaveChanges();
  }

  private static IEnumerable<string> ReadKeys(ResourceManager resources, CultureInfo culture) =>
    resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
      .Cast<DictionaryEntry>()
      .Select(entry => (string)entry.Key);
}
