using System.Net;
using System.Text.Json;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class GetCountriesTests : ApiTestBase
{
  private const string Path = "/countries";
  private const int TotalCountries = 33;

  [OneTimeSetUp]
  public async Task CreateCountriesAsync()
  {
    await SqlServerFixture.ResetAsync(CancellationToken.None).ConfigureAwait(false);
    var numbered = Enumerable.Range(1, 27).Select(number => TestData.CreateCountry(number, $"País {number:00}"));
    var repeated = Enumerable.Range(50, 4).Select(id => TestData.CreateCountry(id, "Repetido"));
    await TestData.SaveAsync(
      [.. numbered, .. repeated, TestData.CreateCountry(90, "México", "bandera-mx"), TestData.CreateCountry(91, "Peña")],
      CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  public async Task ReturnsFirstTenCountriesByDefaultAsync()
  {
    var response = await GetAsync(Path, CancellationToken.None).ConfigureAwait(false);

    var mexico = response.Body[0];
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Names, Is.EqualTo(["México", .. Numbered(1, 9)]));
      Assert.That(mexico.GetProperty("id").GetInt32(), Is.EqualTo(90));
      Assert.That(mexico.GetProperty("flag").GetString(), Is.EqualTo("bandera-mx"));
      Assert.That(response.Body[1].GetProperty("flag").ValueKind, Is.EqualTo(JsonValueKind.Null));
      Assert.That(response.ReadPagination("page"), Is.EqualTo(1));
      Assert.That(response.ReadPagination("page_size"), Is.EqualTo(10));
      Assert.That(response.ReadPagination("total_count"), Is.EqualTo(TotalCountries));
      Assert.That(response.ReadPagination("total_pages"), Is.EqualTo(4));
    });
  }

  [TestCase("Méx", "México")]
  [TestCase("mex", "México")]
  [TestCase("XIC", "México")]
  [TestCase("peñ", "Peña")]
  public async Task FiltersByPartOfTheNameAsync(string name, string expected)
  {
    var response = await GetAsync($"{Path}?name={Uri.EscapeDataString(name)}", CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo([expected]));
  }

  [TestCase("zzz")]
  [TestCase("pena")]
  [TestCase("%")]
  public async Task ReturnsEmptyListWhenNothingMatchesAsync(string name)
  {
    var response = await GetAsync($"{Path}?name={Uri.EscapeDataString(name)}", CancellationToken.None)
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Names, Is.Empty);
      Assert.That(response.ReadPagination("total_count"), Is.Zero);
      Assert.That(response.ReadPagination("total_pages"), Is.Zero);
    });
  }

  [TestCase("")]
  [TestCase("%20%20")]
  public async Task BlankNameMeansNoFilterAsync(string name)
  {
    var response = await GetAsync($"{Path}?name={name}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.ReadPagination("total_count"), Is.EqualTo(TotalCountries));
  }

  [Test]
  public async Task ReturnsTheRequestedPageAsync()
  {
    var secondPage = await GetAsync(Path, CancellationToken.None, """{"page": 2}""").ConfigureAwait(false);
    var largePage = await GetAsync(Path, CancellationToken.None, """{"page": 1, "page_size": 25}""")
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(secondPage.Names, Is.EqualTo(Numbered(10, 19)));
      Assert.That(largePage.Names, Is.EqualTo(["México", .. Numbered(1, 24)]));
      Assert.That(largePage.ReadPagination("total_pages"), Is.EqualTo(2));
    });
  }

  [TestCase(9999)]
  [TestCase(int.MaxValue)]
  public async Task PageBeyondTheLastIsEmptyWithTheRealTotalAsync(int page)
  {
    var response = await GetAsync(Path, CancellationToken.None, $$"""{"page": {{page}}}""").ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Names, Is.Empty);
      Assert.That(response.ReadPagination("total_count"), Is.EqualTo(TotalCountries));
    });
  }

  [TestCase(1)]
  [TestCase(3)]
  [TestCase(100)]
  public async Task AllPagesTogetherContainEveryCountryOnceAsync(int pageSize)
  {
    List<int> identifiers = [];
    var totalPages = 1;
    for (var page = 1; page <= totalPages; page++)
    {
      var response = await GetAsync(Path, CancellationToken.None, $$"""{"page": {{page}}, "page_size": {{pageSize}}}""")
        .ConfigureAwait(false);
      totalPages = response.ReadPagination("total_pages");
      identifiers.AddRange(response.Body.EnumerateArray().Select(item => item.GetProperty("id").GetInt32()));
    }

    Assert.That(identifiers, Has.Count.EqualTo(TotalCountries).And.Unique);
  }

  [TestCase("""{"page": 0}""", "pagination.page")]
  [TestCase("""{"page": "x"}""", "pagination.page")]
  [TestCase("""{"page": 1.5}""", "pagination.page")]
  [TestCase("""{"page_size": 0}""", "pagination.page_size")]
  [TestCase("""{"page_size": 101}""", "pagination.page_size")]
  [TestCase("""{"page_size": "x"}""", "pagination.page_size")]
  [TestCase("{page", "pagination")]
  [TestCase("5", "pagination")]
  public async Task InvalidPaginationIsAValidationErrorAsync(string pagination, string expectedKey)
  {
    var response = await GetAsync(Path, CancellationToken.None, pagination).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
      Assert.That(response.ErrorKeys, Is.EqualTo([expectedKey]));
    });
  }

  [TestCase(null, "Error de validación")]
  [TestCase("fr-FR", "Error de validación")]
  [TestCase("en-US", "Validation error")]
  public async Task MessagesUseTheRequestedLanguageAsync(string? language, string expectedTitle)
  {
    var response = await GetAsync(Path, CancellationToken.None, """{"page": 0}""", language).ConfigureAwait(false);

    Assert.That(response.Title, Is.EqualTo(expectedTitle));
  }

  [Test]
  public async Task UnreachableDatabaseIsServiceUnavailableAsync()
  {
    var response = await SendWithoutDatabaseAsync(HttpMethod.Get, Path, CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
      Assert.That(response.Title, Is.EqualTo("Servicio no disponible"));
    });
  }

  private static IEnumerable<string> Numbered(int first, int last) =>
    Enumerable.Range(first, last - first + 1).Select(number => $"País {number:00}");
}
