using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class CreateUserTests : ApiTestBase
{
  [Test]
  public async Task CreatesAnActiveUserWithItsRoleAsync()
  {
    var response = await PostAsync("/users", TestData.NewUser(), CancellationToken.None).ConfigureAwait(false);

    var id = response.Body.GetProperty("id").GetGuid();
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      var user = await context.Users.Include(item => item.UserRoles)
        .SingleAsync(item => item.Id == id, CancellationToken.None).ConfigureAwait(false);
      Assert.Multiple(() =>
      {
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Location, Does.EndWith($"{BasePath}/users/{id}"));
        Assert.That(user.IsActive, Is.True);
        Assert.That(user.Email, Is.EqualTo(TestData.Email));
        Assert.That(user.CompanyId, Is.EqualTo(TestData.CompanyId));
        Assert.That(user.UserRoles.Select(role => role.RoleId), Is.EqualTo([TestData.SellerRoleId]));
        Assert.That(user.PasswordHash, Is.Not.Empty.And.Not.EqualTo(TestData.Password));
        Assert.That(user.CreatedAt, Is.EqualTo(Clock.GetUtcNow().UtcDateTime));
      });
    }
  }

  [Test]
  public async Task SameEmailInTheSameCompanyIsRejectedAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await PostAsync(
        "/users", TestData.NewUser($"  {TestData.Email.ToUpperInvariant()} "), CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo(["email"]));
  }

  [Test]
  public async Task SameEmailInAnotherCompanyIsRejectedAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await PostAsync(
        "/users", TestData.NewUser(companyId: TestData.OtherCompanyId), CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo(["email"]));
  }

  [Test]
  public async Task MissingFieldsAreRejectedAsync()
  {
    var response = await PostJsonAsync("/users", "{}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EquivalentTo(["email", "password", "company_id", "role_id"]));
  }

  [Test]
  public async Task UnknownRoleIsRejectedAsync()
  {
    var response = await PostAsync("/users", TestData.NewUser(roleId: 999), CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo(["role_id"]));
  }

  [Test]
  public async Task CompanyZeroIsRejectedAsync()
  {
    var response = await PostAsync("/users", TestData.NewUser(companyId: 0), CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo(["company_id"]));
  }

  [Test]
  public async Task NonNumericCompanyIsAMalformedRequestAsync()
  {
    const string json =
      """{"email":"ana@empresa.mx","password":"Secreta123","company_id":"abc","role_id":2}""";

    var response = await PostJsonAsync("/users", json, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.Title, Is.EqualTo("Petición mal formada"));
    Assert.That(await CountUsersAsync().ConfigureAwait(false), Is.Zero);
  }

  [Test]
  public async Task InactiveUserIsSavedAsInactiveAsync()
  {
    var body = new Dictionary<string, object>
    {
      ["email"] = TestData.Email,
      ["password"] = TestData.Password,
      ["company_id"] = TestData.CompanyId,
      ["role_id"] = TestData.SellerRoleId,
      ["is_active"] = false
    };

    var response = await PostAsync("/users", body, CancellationToken.None).ConfigureAwait(false);

    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      var user = await context.Users.SingleAsync(CancellationToken.None).ConfigureAwait(false);
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
      Assert.That(user.IsActive, Is.False);
    }
  }

  private static async Task<int> CountUsersAsync()
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      return await context.Users.CountAsync(CancellationToken.None).ConfigureAwait(false);
    }
  }
}
