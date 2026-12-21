using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class GetRolesTests : ApiTestBase
{
  [Test]
  public async Task ReturnsAllRolesSortedByNameAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync("/roles", CancellationToken.None, token).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Pagination, Is.Null);
      Assert.That(
        response.Body.EnumerateArray().Select(role => (role.GetProperty("id").GetInt32(), role.GetProperty("name").GetString())),
        Is.EqualTo(
        [
          (TestData.AdministratorRoleId, TestData.AdministratorRoleName),
          (TestData.SellerRoleId, TestData.SellerRoleName)
        ]));
    });
  }

  [Test]
  public async Task WithoutTokenIsUnauthorizedAsync() =>
    await AssertUnauthorizedAsync(null).ConfigureAwait(false);

  [Test]
  public async Task TamperedTokenIsUnauthorizedAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    await AssertUnauthorizedAsync(TokenReader.Tamper(token)).ConfigureAwait(false);
  }

  [TestCase("otro-emisor", "neterp")]
  [TestCase("neterp-identity", "otra-audiencia")]
  public async Task TokenFromAnotherIssuerOrAudienceIsUnauthorizedAsync(string issuer, string audience)
  {
    var userId = await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    await AssertUnauthorizedAsync(TokenForgery.Create(userId, Clock.GetUtcNow().UtcDateTime, issuer, audience))
      .ConfigureAwait(false);
  }

  [Test]
  public async Task TokenStopsWorkingExactlyWhenItExpiresAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    Clock.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1));
    var beforeExpiry = await GetAsync("/roles", CancellationToken.None, token).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));

    Assert.That(beforeExpiry.Status, Is.EqualTo(HttpStatusCode.OK));
    await AssertUnauthorizedAsync(token).ConfigureAwait(false);
  }

  private async Task AssertUnauthorizedAsync(string? token)
  {
    var spanish = await GetAsync("/roles", CancellationToken.None, token).ConfigureAwait(false);
    var english = await GetAsync("/roles", CancellationToken.None, token, language: "en-US").ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(spanish.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
      Assert.That(spanish.Title, Is.EqualTo("No autorizado"));
      Assert.That(english.Title, Is.EqualTo("Unauthorized"));
      Assert.That(spanish.Body.TryGetProperty("name", out _), Is.False);
    });
  }
}
