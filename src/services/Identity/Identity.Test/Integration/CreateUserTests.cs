using System.Net;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU1")]
public sealed class CreateUserTests : ApiTestBase
{
  [Test]
  [Category("CA01")]
  public async Task SavesAnActiveUserWithItsRoleAsync()
  {
    var response = await PostAsync("/users", TestData.NewUser(), CancellationToken.None).ConfigureAwait(false);

    var user = (await ReadUsersAsync().ConfigureAwait(false)).Single();
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
      Assert.That(response.Body.GetProperty("id").GetGuid(), Is.EqualTo(user.Id));
      Assert.That(response.Location, Does.EndWith($"{BasePath}/users/{user.Id}"));
      Assert.That(user.IsActive, Is.True);
      Assert.That(user.Email, Is.EqualTo(TestData.Email));
      Assert.That(user.CompanyId, Is.EqualTo(TestData.CompanyId));
      Assert.That(user.CreatedAt, Is.EqualTo(Clock.GetUtcNow().UtcDateTime));
      Assert.That(user.UserRoles.Select(role => role.RoleId), Is.EqualTo([TestData.SellerRoleId]));
      Assert.That(user.PasswordHash, Is.Not.Empty.And.Not.Contain(TestData.Password));
    });
  }

  [Test]
  public async Task RemovesTheOuterSpacesOfTheEmailAsync()
  {
    await CreateUserAsync(CancellationToken.None, $"  {TestData.Email} ").ConfigureAwait(false);

    var users = await ReadUsersAsync().ConfigureAwait(false);
    Assert.That(users.Select(user => user.Email), Is.EqualTo([TestData.Email]));
  }

  [Test]
  public async Task AnInactiveUserIsSavedButCannotLogInAsync()
  {
    var body = new Dictionary<string, object>
    {
      ["email"] = TestData.Email,
      ["password"] = TestData.Password,
      ["company_id"] = TestData.CompanyId,
      ["role_id"] = TestData.SellerRoleId,
      ["is_active"] = false
    };

    var created = await PostAsync("/users", body, CancellationToken.None).ConfigureAwait(false);
    var login = await PostAsync("/login", TestData.Credentials(), CancellationToken.None).ConfigureAwait(false);

    var user = (await ReadUsersAsync().ConfigureAwait(false)).Single();
    Assert.That(created.Status, Is.EqualTo(HttpStatusCode.Created));
    Assert.That(user.IsActive, Is.False);
    Assert.That(login.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  public async Task IgnoresTheTokenSentByTheCallerAsync()
  {
    var response = await PostAsync("/users", TestData.NewUser(), CancellationToken.None, "no-es-un-token")
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
  }

  [TestCase(TestData.Email, TestData.CompanyId, Category = "CA02")]
  [TestCase("  ANA@EMPRESA.MX ", TestData.CompanyId, Category = "CA02")]
  [TestCase(TestData.Email, TestData.OtherCompanyId, Category = "CA03")]
  [TestCase("ANA@EMPRESA.MX", TestData.OtherCompanyId, Category = "CA03")]
  public async Task RejectsARepeatedEmailInAnyCompanyAsync(string email, long companyId)
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await PostAsync("/users", TestData.NewUser(email, companyId: companyId), CancellationToken.None)
      .ConfigureAwait(false);

    AssertRejected(response, "email");
    Assert.That(await ReadUsersAsync().ConfigureAwait(false), Has.Count.EqualTo(1));
  }

  [Test]
  public async Task ReportsEveryMissingValueAsync()
  {
    var response = await PostJsonAsync("/users", "{}", CancellationToken.None).ConfigureAwait(false);

    AssertRejected(response, "email", "password", "company_id", "role_id");
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  [Test]
  public async Task ReportsEveryInvalidValueAsync()
  {
    var response = await PostAsync("/users", TestData.NewUser("sin-arroba", "abc", 0, 999), CancellationToken.None)
      .ConfigureAwait(false);

    AssertRejected(response, "email", "password", "company_id", "role_id");
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  [TestCase("""{"email":"ana@empresa.mx","password":"Secreta123","company_id":"abc","role_id":2}""")]
  [TestCase("""{"email":"ana@empresa.mx","password":"Secreta123","company_id":"1","role_id":2}""")]
  [TestCase("""{"email":""")]
  [TestCase("")]
  public async Task RejectsAMalformedRequestAsync(string json)
  {
    var response = await PostJsonAsync("/users", json, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.Title, Is.EqualTo("Petición mal formada"));
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  private static void AssertRejected(ApiResponse response, params string[] properties)
  {
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EquivalentTo(properties));
  }

  private static async Task AssertNothingWasSavedAsync() =>
    Assert.That(await ReadUsersAsync().ConfigureAwait(false), Is.Empty);

  private static async Task<List<User>> ReadUsersAsync()
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      return await context.Users.AsNoTracking().Include(user => user.UserRoles).ToListAsync(CancellationToken.None)
        .ConfigureAwait(false);
    }
  }
}
