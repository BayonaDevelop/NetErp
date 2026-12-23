using System.Net;
using System.Text.Json;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU2")]
public sealed class GetStatesTests : ChildCatalogTestBase
{
  private const int OtherCountryId = 2;

  protected override string Path => "/states";

  protected override string ParentParameter => "country_id";

  [OneTimeSetUp]
  public async Task CreateStatesAsync()
  {
    await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    var states = Enumerable.Range(101, TotalChildren - 1)
      .Select(id => TestData.CreateState(id, TestData.CountryId, $"Estado {id}"));
    await TestData.SaveAsync(
        [
          .. states,
          TestData.CreateCountry(OtherCountryId, "Otro"),
          TestData.CreateState(200, OtherCountryId, "Jalapa", "escudo")
        ],
        CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  [Category("CA03")]
  public async Task ReturnsTheStatesOfTheCountryAsync() =>
    await AssertPagesOfTwelveAsync(TestData.CountryId, "Estado 101", "id", "name", "coat_of_arms")
      .ConfigureAwait(false);

  [Test]
  [Category("CA03")]
  public async Task TheCoatOfArmsIsEmptyWhenItIsNotRegisteredAsync()
  {
    var without = await GetChildrenAsync(TestData.CountryId, CancellationToken.None).ConfigureAwait(false);
    var with = await GetChildrenAsync(OtherCountryId, CancellationToken.None).ConfigureAwait(false);

    Assert.That(without.Body[0].GetProperty("coat_of_arms").ValueKind, Is.EqualTo(JsonValueKind.Null));
    Assert.That(with.Body[0].GetProperty("coat_of_arms").GetString(), Is.EqualTo("escudo"));
  }

  [Test]
  [Category("CA04")]
  public async Task FiltersByNameWithinTheCountryAsync()
  {
    var response = await GetChildrenAsync(TestData.CountryId, CancellationToken.None, "Jal").ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(["Jalisco"]));
  }

  [TestCase("", "El identificador del país es obligatorio.")]
  [TestCase("99999999999", "El identificador está fuera del rango permitido.")]
  [Category("FR-007")]
  public async Task RejectsAnEmptyOrTooLargeCountryAsync(string countryId, string message)
  {
    var response = await GetAsync($"{Path}?{ParentParameter}={countryId}", CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.FirstError(ParentParameter), Is.EqualTo(message));
  }
}
