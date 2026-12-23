using System.Net;
using System.Text.Json;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU4")]
[Category("FR-015")]
public sealed class LogoutTests : ApiTestBase
{
  private TokensResponse _sessionA = null!;
  private TokensResponse _sessionB = null!;

  [SetUp]
  public async Task OpenTwoSessionsAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    _sessionA = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    _sessionB = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));
  }

  [Test]
  [Category("CA08")]
  public async Task RevokesTheRefreshTokensOfEverySessionAsync()
  {
    var logout = await LogoutAsync(_sessionA.AccessToken).ConfigureAwait(false);

    var refreshA = await RefreshAsync(_sessionA.RefreshToken).ConfigureAwait(false);
    var refreshB = await RefreshAsync(_sessionB.RefreshToken).ConfigureAwait(false);
    Assert.That(logout.Status, Is.EqualTo(HttpStatusCode.NoContent));
    Assert.That(refreshA.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    Assert.That(refreshB.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  [Category("CA13")]
  public async Task RejectsTheUnexpiredAccessTokensOfEverySessionAsync()
  {
    var before = await GetRolesStatusAsync(_sessionB.AccessToken).ConfigureAwait(false);

    await LogoutAsync(_sessionA.AccessToken).ConfigureAwait(false);

    Assert.That(before, Is.EqualTo(HttpStatusCode.OK));
    foreach (var session in (TokensResponse[])[_sessionA, _sessionB])
    {
      Assert.That(TokenReader.Read(session.AccessToken).ValidTo, Is.GreaterThan(Clock.GetUtcNow().UtcDateTime));
      Assert.That(
        await GetRolesStatusAsync(session.AccessToken).ConfigureAwait(false), Is.EqualTo(HttpStatusCode.Unauthorized));
    }
  }

  [TestCase("1")]
  [TestCase("10")]
  [TestCase("1440")]
  [Category("CA13")]
  public async Task RejectsTheTokenWhateverItsLifetimeAsync(string tokenTimeOut)
  {
    using var factory = new IdentityApiFactory(
      SqlServerFixture.ConnectionString, IdentityApiFactory.TestSigningKey, tokenTimeOut);
    using var client = factory.CreateClient();
    var login = await SendAsync(
        client, HttpMethod.Post, "/login", JsonSerializer.Serialize(TestData.Credentials()), CancellationToken.None)
      .ConfigureAwait(false);
    var token = login.Text("access_token");
    factory.Clock.Advance(TimeSpan.FromSeconds(1));

    var before = await SendAsync(client, HttpMethod.Get, "/roles", null, CancellationToken.None, token)
      .ConfigureAwait(false);
    var logout = await SendAsync(client, HttpMethod.Post, "/logout", null, CancellationToken.None, token)
      .ConfigureAwait(false);
    var after = await SendAsync(client, HttpMethod.Get, "/roles", null, CancellationToken.None, token)
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(before.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(logout.Status, Is.EqualTo(HttpStatusCode.NoContent));
      Assert.That(after.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    });
  }

  [Test]
  public async Task ATokenIssuedInTheSameSecondIsRejectedAsync()
  {
    await LogoutAsync(_sessionA.AccessToken).ConfigureAwait(false);
    var sameSecond = await LoginAsync(CancellationToken.None).ConfigureAwait(false);

    var status = await GetRolesStatusAsync(sameSecond.AccessToken).ConfigureAwait(false);

    Assert.That(status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  public async Task ALaterLoginWorksWhileTheOldTokensStayRejectedAsync()
  {
    await LogoutAsync(_sessionA.AccessToken).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));

    var session = await LoginAsync(CancellationToken.None).ConfigureAwait(false);

    var newStatus = await GetRolesStatusAsync(session.AccessToken).ConfigureAwait(false);
    var oldStatus = await GetRolesStatusAsync(_sessionB.AccessToken).ConfigureAwait(false);
    var refresh = await RefreshAsync(session.RefreshToken).ConfigureAwait(false);
    Assert.That(newStatus, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(oldStatus, Is.EqualTo(HttpStatusCode.Unauthorized));
    Assert.That(refresh.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task DoesNotCloseTheSessionsOfOtherUsersAsync()
  {
    await CreateUserAsync(CancellationToken.None, TestData.OtherEmail).ConfigureAwait(false);
    var other = await LoginAsync(CancellationToken.None, TestData.OtherEmail).ConfigureAwait(false);

    await LogoutAsync(_sessionA.AccessToken).ConfigureAwait(false);

    var status = await GetRolesStatusAsync(other.AccessToken).ConfigureAwait(false);
    var refresh = await RefreshAsync(other.RefreshToken).ConfigureAwait(false);
    Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(refresh.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  private async Task<HttpStatusCode> GetRolesStatusAsync(string token) =>
    (await GetAsync("/roles", CancellationToken.None, token).ConfigureAwait(false)).Status;
}
