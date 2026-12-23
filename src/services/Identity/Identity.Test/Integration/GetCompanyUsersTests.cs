using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU5")]
[Category("FR-016")]
public sealed class GetCompanyUsersTests : ApiTestBase
{
  private const long BigCompanyId = 10;
  private const int BigCompanyUsers = 12;

  private string _token = null!;

  [SetUp]
  public async Task LogInAsync() =>
    _token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

  [Test]
  [Category("CA09")]
  public async Task ReturnsTheUsersInPagesSortedByEmailAsync()
  {
    for (var number = BigCompanyUsers; number >= 1; number--)
    {
      await CreateUserAsync(CancellationToken.None, CreateEmail(number), BigCompanyId).ConfigureAwait(false);
    }

    var first = await GetUsersAsync(BigCompanyId).ConfigureAwait(false);
    var second = await GetUsersAsync(BigCompanyId, """{"page":2}""").ConfigureAwait(false);
    var small = await GetUsersAsync(BigCompanyId, """{"page":3,"page_size":5}""").ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(first.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(ReadEmails(first), Is.EqualTo(Enumerable.Range(1, 10).Select(CreateEmail)));
      Assert.That(ReadEmails(second), Is.EqualTo([CreateEmail(11), CreateEmail(12)]));
      Assert.That(ReadEmails(small), Is.EqualTo([CreateEmail(11), CreateEmail(12)]));
      AssertPagination(first, 1, 10, BigCompanyUsers, 2);
      AssertPagination(second, 2, 10, BigCompanyUsers, 2);
      AssertPagination(small, 3, 5, BigCompanyUsers, 3);
    });
  }

  [Test]
  public async Task EachUserIncludesItsStatusAndItsRoleAsync()
  {
    var response = await GetUsersAsync(TestData.CompanyId).ConfigureAwait(false);

    var user = response.Body[0];
    Assert.Multiple(() =>
    {
      Assert.That(
        user.EnumerateObject().Select(property => property.Name), Is.EquivalentTo(["id", "email", "is_active", "role"]));
      Assert.That(user.GetProperty("is_active").GetBoolean(), Is.True);
      Assert.That(user.GetProperty("role").GetProperty("id").GetInt32(), Is.EqualTo(TestData.SellerRoleId));
      Assert.That(user.GetProperty("role").GetProperty("name").GetString(), Is.EqualTo(TestData.SellerRoleName));
    });
  }

  [Test]
  public async Task ACompanyWithoutUsersReturnsAnEmptyListAsync()
  {
    var response = await GetUsersAsync(999).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(ReadEmails(response), Is.Empty);
    AssertPagination(response, 1, 10, 0, 0);
  }

  [Test]
  public async Task APageBeyondTheLastIsEmptyWithTheRealTotalsAsync()
  {
    var response = await GetUsersAsync(TestData.CompanyId, """{"page":5}""").ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(ReadEmails(response), Is.Empty);
    AssertPagination(response, 5, 10, 1, 1);
  }

  [Test]
  public async Task AnyAuthenticatedUserCanQueryAnotherCompanyAsync()
  {
    await CreateUserAsync(CancellationToken.None, TestData.OtherEmail, TestData.OtherCompanyId).ConfigureAwait(false);

    var response = await GetUsersAsync(TestData.OtherCompanyId).ConfigureAwait(false);

    Assert.That(ReadEmails(response), Is.EqualTo([TestData.OtherEmail]));
  }

  [TestCase("""{"page":0}""", "pagination.page")]
  [TestCase("""{"page":"abc"}""", "pagination.page")]
  [TestCase("""{"page_size":0}""", "pagination.page_size")]
  [TestCase("""{"page_size":101}""", "pagination.page_size")]
  [TestCase("""{"page_size":"abc"}""", "pagination.page_size")]
  public async Task RejectsAnInvalidPaginationAsync(string pagination, string property)
  {
    var response = await GetUsersAsync(TestData.CompanyId, pagination).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo([property]));
  }

  [TestCase("")]
  [TestCase("?company_id=")]
  [TestCase("?company_id=abc")]
  [TestCase("?company_id=0")]
  [TestCase("?company_id=-1")]
  [TestCase("?company_id=99999999999999999999")]
  public async Task RejectsAMissingOrInvalidCompanyAsync(string query)
  {
    var response = await GetAsync($"/users{query}", CancellationToken.None, _token).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo(["company_id"]));
  }

  private async Task<ApiResponse> GetUsersAsync(long companyId, string? pagination = null) =>
    await GetAsync($"/users?company_id={companyId}", CancellationToken.None, _token, pagination).ConfigureAwait(false);

  private static void AssertPagination(ApiResponse response, int page, int pageSize, int totalCount, int totalPages)
  {
    string[] properties = ["page", "page_size", "total_count", "total_pages"];
    Assert.That(properties.Select(response.ReadPagination), Is.EqualTo([page, pageSize, totalCount, totalPages]));
  }

  private static string CreateEmail(int number) => $"usuario{number:00}@empresa.mx";

  private static IEnumerable<string> ReadEmails(ApiResponse response) =>
    response.Body.EnumerateArray().Select(user => user.GetProperty("email").GetString()!);
}
