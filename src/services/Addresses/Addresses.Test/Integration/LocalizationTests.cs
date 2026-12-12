using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using Addresses.Application.Resources;
using Addresses.Domain.Entities;
using Commons.I18n;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class LocalizationTests : ApiTestBase
{
  private static readonly TestCaseData[] MessageClasses =
  [
    new TestCaseData(typeof(CommonMessages), CommonMessages.Resources).SetArgDisplayNames(nameof(CommonMessages)),
    new TestCaseData(typeof(AddressesMessages), AddressesMessages.Resources)
      .SetArgDisplayNames(nameof(AddressesMessages))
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

  [TestCase(null, "Error de validación", "La calle principal es obligatoria.")]
  [TestCase("es-MX", "Error de validación", "La calle principal es obligatoria.")]
  [TestCase("en-US", "Validation error", "The main street is required.")]
  public async Task ValidationErrorUsesTheRequestedLanguageAsync(string? language, string title, string message)
  {
    var response = await PostAsync("{}", CancellationToken.None, language).ConfigureAwait(false);

    Assert.That(response.Title, Is.EqualTo(title));
    Assert.That(response.Body.GetProperty("errors").GetProperty("street")[0].GetString(), Is.EqualTo(message));
  }

  [TestCase(null, "No encontrado")]
  [TestCase("en-US", "Not found")]
  public async Task NotFoundErrorUsesTheRequestedLanguageAsync(string? language, string title)
  {
    var response = await GetAsync("/999999999", CancellationToken.None, language: language).ConfigureAwait(false);

    Assert.That(response.Title, Is.EqualTo(title));
  }

  [TestCase(null, "Datos inconsistentes")]
  [TestCase("en-US", "Inconsistent data")]
  public async Task InconsistentDataErrorUsesTheRequestedLanguageAsync(string? language, string title)
  {
    var hierarchy = await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    var address = new Address { StreetId = hierarchy.StreetId };
    await TestData.SaveAsync([address], CancellationToken.None).ConfigureAwait(false);
    await SqlServerFixture.ExecuteAsync("DELETE FROM [addresses].[Locality]", CancellationToken.None)
      .ConfigureAwait(false);

    var response = await GetAsync($"/{address.Id}", CancellationToken.None, language: language).ConfigureAwait(false);

    Assert.That(response.Title, Is.EqualTo(title));
  }

  [TestCase(null, "Servicio no disponible")]
  [TestCase("en-US", "Service unavailable")]
  public async Task ServiceUnavailableErrorUsesTheRequestedLanguageAsync(string? language, string title)
  {
    var response = await SendWithoutDatabaseAsync(
        HttpMethod.Get, "/settlement-types", CancellationToken.None, language: language)
      .ConfigureAwait(false);

    Assert.That(response.Title, Is.EqualTo(title));
  }

  private static IEnumerable<string> ReadKeys(ResourceManager resources, CultureInfo culture) =>
    resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
      .Cast<DictionaryEntry>()
      .Select(entry => (string)entry.Key);
}
