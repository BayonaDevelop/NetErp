using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class LogoutTests : ApiTestBase
{
  [Test]
  public async Task LogoutRevokesTheRefreshTokensOfEverySessionAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var sessionA = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    var sessionB = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));

    var logout = await PostAsync("/logout", null, CancellationToken.None, sessionA.AccessToken).ConfigureAwait(false);
    var refresh = await PostAsync(
        "/refresh-token", new Dictionary<string, string> { ["refresh_token"] = sessionB.RefreshToken },
        CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(logout.Status, Is.EqualTo(HttpStatusCode.NoContent));
    Assert.That(refresh.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  public async Task AccessTokensIssuedBeforeTheLogoutAreRejectedAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var sessionA = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    var sessionB = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));

    await PostAsync("/logout", null, CancellationToken.None, sessionA.AccessToken).ConfigureAwait(false);
    var roles = await GetAsync("/roles", CancellationToken.None, sessionB.AccessToken).ConfigureAwait(false);

    Assert.That(roles.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  public async Task TokenIssuedInTheSameSecondOfTheLogoutIsRejectedAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var sessionA = await LoginAsync(CancellationToken.None).ConfigureAwait(false);

    await PostAsync("/logout", null, CancellationToken.None, sessionA.AccessToken).ConfigureAwait(false);
    var sameSecond = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    var roles = await GetAsync("/roles", CancellationToken.None, sameSecond.AccessToken).ConfigureAwait(false);

    Assert.That(roles.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  public async Task NewLoginAfterTheLogoutWorksAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var session = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    await PostAsync("/logout", null, CancellationToken.None, session.AccessToken).ConfigureAwait(false);

    Clock.Advance(TimeSpan.FromSeconds(1));
    var newSession = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    var roles = await GetAsync("/roles", CancellationToken.None, newSession.AccessToken).ConfigureAwait(false);
    var refresh = await PostAsync(
        "/refresh-token", new Dictionary<string, string> { ["refresh_token"] = newSession.RefreshToken },
        CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(roles.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(refresh.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task LogoutWithoutTokenIsUnauthorizedAsync()
  {
    var response = await PostAsync("/logout", null, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  public async Task LogoutWithARejectedTokenIsUnauthorizedAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var session = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    await PostAsync("/logout", null, CancellationToken.None, session.AccessToken).ConfigureAwait(false);

    var response = await PostAsync("/logout", null, CancellationToken.None, session.AccessToken).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }
}
