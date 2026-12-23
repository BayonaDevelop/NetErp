using System.Net;
using System.Text.Json;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU1")]
public sealed class GetCountriesTests : ApiTestBase
{
  private const string Path = "/countries";
  private const int MexicoId = 90;
  private const int TotalCountries = 33;

  [OneTimeSetUp]
  public async Task CreateCountriesAsync()
  {
    await SqlServerFixture.ResetAsync(CancellationToken.None).ConfigureAwait(false);
    var numbered = Enumerable.Range(1, 27).Select(number => TestData.CreateCountry(number, CreateName(number)));
    var repeated = Enumerable.Range(50, 4).Select(id => TestData.CreateCountry(id, "Repetido"));
    await TestData.SaveAsync(
        [
          .. numbered,
          .. repeated,
          TestData.CreateCountry(MexicoId, "México", "bandera-mx"),
          TestData.CreateCountry(91, "Peña")
        ],
        CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  [Category("CA01")]
  public async Task ReturnsTheFirstTenCountriesByDefaultAsync()
  {
    var response = await GetAsync(Path, CancellationToken.None).ConfigureAwait(false);

    var mexico = response.Body[0];
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Names, Is.EqualTo(["México", .. CreateNames(1, 9)]));
      Assert.That(
        mexico.EnumerateObject().Select(property => property.Name), Is.EquivalentTo(["id", "name", "flag"]));
      Assert.That(mexico.GetProperty("id").GetInt32(), Is.EqualTo(MexicoId));
      Assert.That(mexico.GetProperty("flag").GetString(), Is.EqualTo("bandera-mx"));
      Assert.That(response.Body[1].GetProperty("flag").ValueKind, Is.EqualTo(JsonValueKind.Null));
      AssertPagination(response, 1, 10, TotalCountries, 4);
    });
  }

  [Test]
  [Category("FR-003")]
  public async Task ReturnsTheRequestedPageAsync()
  {
    var second = await GetAsync(Path, CancellationToken.None, """{"page":2}""").ConfigureAwait(false);
    var large = await GetAsync(Path, CancellationToken.None, """{"page":1,"page_size":25}""").ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(second.Names, Is.EqualTo(CreateNames(10, 19)));
      Assert.That(large.Names, Is.EqualTo(["México", .. CreateNames(1, 24)]));
      AssertPagination(large, 1, 25, TotalCountries, 2);
    });
  }

  [TestCase(1)]
  [TestCase(3)]
  [TestCase(100)]
  [Category("SC-003")]
  public async Task TheSumOfThePagesContainsEveryCountryOnceAsync(int pageSize)
  {
    List<int> identifiers = [];
    var totalPages = 1;
    for (var page = 1; page <= totalPages; page++)
    {
      var response = await GetAsync(Path, CancellationToken.None, $$"""{"page":{{page}},"page_size":{{pageSize}}}""")
        .ConfigureAwait(false);
      Assert.That(response.Names, Has.Length.LessThanOrEqualTo(pageSize));
      totalPages = response.ReadPagination("total_pages");
      identifiers.AddRange(response.Body.EnumerateArray().Select(country => country.GetProperty("id").GetInt32()));
    }

    Assert.That(identifiers, Has.Count.EqualTo(TotalCountries).And.Unique);
  }

  [TestCase(5)]
  [TestCase(int.MaxValue)]
  [Category("FR-004")]
  public async Task APageBeyondTheLastIsEmptyWithTheRealTotalsAsync(int page)
  {
    var response = await GetAsync(Path, CancellationToken.None, $$"""{"page":{{page}}}""").ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Names, Is.Empty);
    AssertPagination(response, page, 10, TotalCountries, 4);
  }

  [TestCase("Méx", "México", Category = "CA02")]
  [TestCase("mex", "México")]
  [TestCase("XIC", "México")]
  [TestCase(" Méx ", "México")]
  [TestCase("peñ", "Peña")]
  [Category("FR-006")]
  public async Task FiltersByPartOfTheNameAsync(string name, string expected)
  {
    var response = await FilterAsync(name).ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo([expected]));
  }

  [TestCase("zzz")]
  [TestCase("pena")]
  [TestCase("%")]
  [TestCase("_")]
  [TestCase("[M]")]
  [Category("FR-006")]
  public async Task ReturnsAnEmptyListWhenNothingMatchesAsync(string name)
  {
    var response = await FilterAsync(name).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Names, Is.Empty);
    AssertPagination(response, 1, 10, 0, 0);
  }

  [TestCase("")]
  [TestCase("  ")]
  [Category("FR-006")]
  public async Task ABlankNameMeansNoFilterAsync(string name)
  {
    var response = await FilterAsync(name).ConfigureAwait(false);

    Assert.That(response.ReadPagination("total_count"), Is.EqualTo(TotalCountries));
  }

  [TestCase("""{"page":0}""", "pagination.page")]
  [TestCase("""{"page":"x"}""", "pagination.page")]
  [TestCase("""{"page":1.5}""", "pagination.page")]
  [TestCase("""{"page_size":0}""", "pagination.page_size")]
  [TestCase("""{"page_size":101}""", "pagination.page_size")]
  [TestCase("""{"page_size":"x"}""", "pagination.page_size")]
  [TestCase("""{"page":0,"page_size":0}""", "pagination.page pagination.page_size")]
  [TestCase("{page", "pagination")]
  [TestCase("5", "pagination")]
  [Category("FR-003")]
  public async Task RejectsAnInvalidPaginationAsync(string pagination, string properties)
  {
    var response = await GetAsync(Path, CancellationToken.None, pagination).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EquivalentTo(properties.Split(' ')));
  }

  private async Task<ApiResponse> FilterAsync(string name) =>
    await GetAsync($"{Path}?name={Uri.EscapeDataString(name)}", CancellationToken.None).ConfigureAwait(false);

  private static string CreateName(int number) => $"País {number:00}";

  private static IEnumerable<string> CreateNames(int first, int last) =>
    Enumerable.Range(first, last - first + 1).Select(CreateName);
}
