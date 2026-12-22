using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class GetCompanyUsersTests : ApiTestBase
{
  private const long BigCompany = 10;

  [Test]
  public async Task ReturnsTheUsersOfTheCompanyInPagesAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);
    for (var number = 12; number >= 1; number--)
    {
      await CreateUserAsync(CancellationToken.None, $"usuario{number:00}@empresa.mx", BigCompany).ConfigureAwait(false);
    }

    var first = await GetAsync($"/users?company_id={BigCompany}", CancellationToken.None, token).ConfigureAwait(false);
    var second = await GetAsync(
        $"/users?company_id={BigCompany}", CancellationToken.None, token, """{"page":2}""")
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(first.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(Emails(first), Is.EqualTo(Enumerable.Range(1, 10).Select(number => $"usuario{number:00}@empresa.mx")));
      Assert.That(Emails(second), Is.EqualTo(["usuario11@empresa.mx", "usuario12@empresa.mx"]));
      Assert.That(first.ReadPagination("total_count"), Is.EqualTo(12));
      Assert.That(first.ReadPagination("total_pages"), Is.EqualTo(2));
      Assert.That(second.ReadPagination("page"), Is.EqualTo(2));
      var role = first.Body[0].GetProperty("role");
      Assert.That(role.GetProperty("id").GetInt32(), Is.EqualTo(TestData.SellerRoleId));
      Assert.That(role.GetProperty("name").GetString(), Is.EqualTo(TestData.SellerRoleName));
      Assert.That(first.Body[0].GetProperty("is_active").GetBoolean(), Is.True);
    });
  }

  [Test]
  public async Task CompanyWithoutUsersReturnsAnEmptyListAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync("/users?company_id=999", CancellationToken.None, token).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Body.GetArrayLength(), Is.Zero);
      Assert.That(response.ReadPagination("total_count"), Is.Zero);
      Assert.That(response.ReadPagination("total_pages"), Is.Zero);
    });
  }

  [Test]
  public async Task PageBeyondTheLastReturnsAnEmptyListWithTheRealTotalAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync(
        $"/users?company_id={TestData.CompanyId}", CancellationToken.None, token, """{"page":5}""")
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Body.GetArrayLength(), Is.Zero);
      Assert.That(response.ReadPagination("total_count"), Is.EqualTo(1));
      Assert.That(response.ReadPagination("total_pages"), Is.EqualTo(1));
    });
  }

  [TestCase("""{"page_size":0}""")]
  [TestCase("""{"page_size":101}""")]
  [TestCase("""{"page_size":"abc"}""")]
  public async Task InvalidPageSizeIsRejectedAsync(string pagination)
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync(
        $"/users?company_id={TestData.CompanyId}", CancellationToken.None, token, pagination)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
  }

  [TestCase("")]
  [TestCase("?company_id=abc")]
  [TestCase("?company_id=0")]
  [TestCase("?company_id=99999999999999999999")]
  public async Task InvalidCompanyIsRejectedAsync(string query)
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync($"/users{query}", CancellationToken.None, token).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo(["company_id"]));
  }

  [Test]
  public async Task AnyAuthenticatedUserCanQueryAnotherCompanyAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);
    await CreateUserAsync(CancellationToken.None, "luis@empresa.mx", TestData.OtherCompanyId).ConfigureAwait(false);

    var response = await GetAsync(
        $"/users?company_id={TestData.OtherCompanyId}", CancellationToken.None, token)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Body.GetArrayLength(), Is.EqualTo(1));
  }

  [Test]
  public async Task WithoutTokenIsUnauthorizedAsync()
  {
    var response = await GetAsync($"/users?company_id={TestData.CompanyId}", CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  private static IEnumerable<string> Emails(ApiResponse response) =>
    response.Body.EnumerateArray().Select(user => user.GetProperty("email").GetString()!);
}
