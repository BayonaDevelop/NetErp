using System.Net;

namespace Addresses.Test.Integration;

public abstract class ChildCatalogTestBase : ApiTestBase
{
  protected abstract string Path { get; }

  protected abstract string ParentParameter { get; }

  protected async Task<ApiResponse> GetChildrenAsync(
    long parentId, CancellationToken cancellationToken, string? name = null)
  {
    var filter = name is null ? string.Empty : $"&name={Uri.EscapeDataString(name)}";
    return await GetAsync($"{Path}?{ParentParameter}={parentId}{filter}", cancellationToken).ConfigureAwait(false);
  }

  protected static void AssertFirstPageOfTwelve(ApiResponse response, string expectedFirstName)
  {
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Names, Has.Length.EqualTo(10).And.Ordered);
      Assert.That(response.Names[0], Is.EqualTo(expectedFirstName));
      Assert.That(response.Body[0].GetProperty("id").GetInt64(), Is.Positive);
      Assert.That(response.ReadPagination("total_count"), Is.EqualTo(12));
      Assert.That(response.ReadPagination("total_pages"), Is.EqualTo(2));
    });
  }

  protected static void AssertOnlyIdAndName(ApiResponse response)
  {
    var properties = response.Body[0].EnumerateObject().Select(property => property.Name);
    Assert.That(properties, Is.EquivalentTo(["id", "name"]));
  }

  [Test]
  public async Task UnknownParentReturnsAnEmptyListAsync()
  {
    var response = await GetChildrenAsync(999_999, CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Names, Is.Empty);
      Assert.That(response.ReadPagination("total_count"), Is.Zero);
      Assert.That(response.ReadPagination("total_pages"), Is.Zero);
    });
  }

  [TestCase("", "es obligatorio.")]
  [TestCase("?{0}=", "es obligatorio.")]
  [TestCase("?{0}=abc", "El identificador debe ser un número entero.")]
  [TestCase("?{0}=99999999999999999999", "El identificador está fuera del rango permitido.")]
  public async Task MissingOrInvalidParentIsAValidationErrorAsync(string query, string expectedMessage)
  {
    var response = await GetAsync($"{Path}{string.Format(query, ParentParameter)}", CancellationToken.None)
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
      Assert.That(response.ErrorKeys, Is.EqualTo([ParentParameter]));
      Assert.That(
        response.Body.GetProperty("errors").GetProperty(ParentParameter)[0].GetString(), Does.EndWith(expectedMessage));
    });
  }

  [Test]
  public async Task InvalidPaginationIsAValidationErrorAsync()
  {
    var response = await GetAsync($"{Path}?{ParentParameter}=1", CancellationToken.None, """{"page_size": 101}""")
      .ConfigureAwait(false);

    Assert.That(response.ErrorKeys, Is.EqualTo(["pagination.page_size"]));
  }
}
