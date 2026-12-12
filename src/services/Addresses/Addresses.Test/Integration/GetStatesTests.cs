using System.Net;
using System.Text.Json;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class GetStatesTests : ChildCatalogTestBase
{
  private const int OtherCountryId = 2;

  protected override string Path => "/states";

  protected override string ParentParameter => "country_id";

  [OneTimeSetUp]
  public async Task CreateStatesAsync()
  {
    await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    var states = Enumerable.Range(101, 11).Select(id => TestData.CreateState(id, TestData.CountryId, $"Estado {id}"));
    await TestData.SaveAsync(
      [.. states,
        TestData.CreateCountry(OtherCountryId, "Otro"),
        TestData.CreateState(200, OtherCountryId, "Jalapa", "escudo")],
      CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  public async Task ReturnsTheStatesOfTheCountryAsync()
  {
    var response = await GetChildrenAsync(TestData.CountryId, CancellationToken.None).ConfigureAwait(false);

    AssertFirstPageOfTwelve(response, "Estado 101");
    Assert.That(response.Body[0].GetProperty("coat_of_arms").ValueKind, Is.EqualTo(JsonValueKind.Null));
  }

  [Test]
  public async Task FiltersByNameWithinTheCountryAsync()
  {
    var response = await GetChildrenAsync(TestData.CountryId, CancellationToken.None, "Jal").ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(["Jalisco"]));
  }

  [TestCase("99999999999")]
  [TestCase("-99999999999")]
  public async Task CountryOutOfRangeIsAValidationErrorAsync(string countryId)
  {
    var response = await GetAsync($"{Path}?{ParentParameter}={countryId}", CancellationToken.None)
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
      Assert.That(
        response.Body.GetProperty("errors").GetProperty(ParentParameter)[0].GetString(),
        Is.EqualTo("El identificador está fuera del rango permitido."));
    });
  }

  [Test]
  public async Task IncludesTheCoatOfArmsAsync()
  {
    var response = await GetChildrenAsync(OtherCountryId, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Body[0].GetProperty("coat_of_arms").GetString(), Is.EqualTo("escudo"));
  }
}
