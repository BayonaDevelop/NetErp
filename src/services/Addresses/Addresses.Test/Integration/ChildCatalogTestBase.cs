using System.Net;

namespace Addresses.Test.Integration;

/// <summary>
/// Pruebas comunes de los catálogos paginados que exigen el identificador de su nivel padre (HU2 a HU4, HU6 y HU7).
/// </summary>
public abstract class ChildCatalogTestBase : ApiTestBase
{
  protected const int TotalChildren = 12;

  protected abstract string Path { get; }

  protected abstract string ParentParameter { get; }

  protected async Task<ApiResponse> GetChildrenAsync(
    long parentId, CancellationToken cancellationToken, string? name = null, string? pagination = null)
  {
    var filter = name is null ? string.Empty : $"&name={Uri.EscapeDataString(name)}";
    return await GetAsync($"{Path}?{ParentParameter}={parentId}{filter}", cancellationToken, pagination)
      .ConfigureAwait(false);
  }

  protected async Task AssertPagesOfTwelveAsync(long parentId, string firstName, params string[] properties)
  {
    var first = await GetChildrenAsync(parentId, CancellationToken.None).ConfigureAwait(false);
    var second = await GetChildrenAsync(parentId, CancellationToken.None, pagination: """{"page":2}""")
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(first.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(first.Names, Has.Length.EqualTo(10));
      Assert.That(first.Names[0], Is.EqualTo(firstName));
      Assert.That(second.Names, Has.Length.EqualTo(2));
      Assert.That((string[])[.. first.Names, .. second.Names], Is.Ordered);
      Assert.That(
        first.Body[0].EnumerateObject().Select(property => property.Name), Is.EquivalentTo(properties));
      Assert.That(first.Body[0].GetProperty("id").GetInt64(), Is.Positive);
      AssertPagination(first, 1, 10, TotalChildren, 2);
      AssertPagination(second, 2, 10, TotalChildren, 2);
    });
  }

  [Test]
  [Category("FR-007")]
  public async Task AnUnknownParentReturnsAnEmptyListAsync()
  {
    var response = await GetChildrenAsync(999_999, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Names, Is.Empty);
    AssertPagination(response, 1, 10, 0, 0);
  }

  [TestCase("", "es obligatorio.")]
  [TestCase("?{0}=", "es obligatorio.")]
  [TestCase("?{0}=abc", "El identificador debe ser un número entero.")]
  [TestCase("?{0}=99999999999999999999", "El identificador está fuera del rango permitido.")]
  [Category("FR-007")]
  public async Task RejectsAMissingOrInvalidParentAsync(string query, string message)
  {
    var response = await GetAsync($"{Path}{string.Format(query, ParentParameter)}", CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo([ParentParameter]));
    Assert.That(response.FirstError(ParentParameter), Does.EndWith(message));
  }

  [TestCase("""{"page":0}""", "pagination.page")]
  [TestCase("""{"page_size":101}""", "pagination.page_size")]
  [Category("FR-003")]
  public async Task RejectsAnInvalidPaginationAsync(string pagination, string property)
  {
    var response = await GetChildrenAsync(1, CancellationToken.None, pagination: pagination).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo([property]));
  }
}
