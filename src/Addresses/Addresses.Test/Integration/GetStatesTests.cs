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
    await TestData.CreateHierarchyAsync().ConfigureAwait(false);
    var states = Enumerable.Range(101, 11).Select(id => TestData.CreateState(id, TestData.CountryId, $"Estado {id}"));
    await TestData.SaveAsync(
      [.. states,
        TestData.CreateCountry(OtherCountryId, "Otro"),
        TestData.CreateState(200, OtherCountryId, "Jalapa", "escudo")])
      .ConfigureAwait(false);
  }

  [Test]
  public async Task ReturnsTheStatesOfTheCountryAsync()
  {
    var response = await GetChildrenAsync(TestData.CountryId).ConfigureAwait(false);

    AssertFirstPageOfTwelve(response, "Estado 101");
    Assert.That(response.Body[0].GetProperty("coat_of_arms").ValueKind, Is.EqualTo(JsonValueKind.Null));
  }

  [Test]
  public async Task FiltersByNameWithinTheCountryAsync()
  {
    var response = await GetChildrenAsync(TestData.CountryId, "Jal").ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(new[] { "Jalisco" }));
  }

  [Test]
  public async Task IncludesTheCoatOfArmsAsync()
  {
    var response = await GetChildrenAsync(OtherCountryId).ConfigureAwait(false);

    Assert.That(response.Body[0].GetProperty("coat_of_arms").GetString(), Is.EqualTo("escudo"));
  }
}
