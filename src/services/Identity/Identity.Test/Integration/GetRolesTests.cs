using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU7")]
[Category("FR-018")]
public sealed class GetRolesTests : ApiTestBase
{
  [Test]
  [Category("CA12")]
  public async Task ReturnsEveryRoleSortedByNameWithoutPagingAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync("/roles", CancellationToken.None, token).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Pagination, Is.Null);
      Assert.That(
        response.Body.EnumerateArray()
          .Select(role => (role.GetProperty("id").GetInt32(), role.GetProperty("name").GetString())),
        Is.EqualTo(
        [
          (TestData.AdministratorRoleId, TestData.AdministratorRoleName),
          (TestData.SellerRoleId, TestData.SellerRoleName)
        ]));
    });
  }
}
