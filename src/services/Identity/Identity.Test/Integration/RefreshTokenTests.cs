using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class RefreshTokenTests : ApiTestBase
{
  [Test]
  public async Task RefreshReturnsANewPairAndRevokesTheOldTokenAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await RefreshAsync(tokens.RefreshToken, "10.3.0.1").ConfigureAwait(false);

    var stored = await RefreshTokensReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Text("refresh_token"), Is.Not.EqualTo(tokens.RefreshToken));
      Assert.That(response.Text("access_token"), Is.Not.Empty);
      Assert.That(response.Text("token_type"), Is.EqualTo("Bearer"));
      Assert.That(stored, Has.Count.EqualTo(2));
      Assert.That(stored[0].RevokedAt, Is.Not.Null);
      Assert.That(stored[1].RevokedAt, Is.Null);
      Assert.That(stored[1].CreatedByIp, Is.EqualTo("10.3.0.1"));
    });
  }

  [Test]
  public async Task ReusingATokenRevokesAllTheUserTokensAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    var renewed = await RefreshAsync(tokens.RefreshToken).ConfigureAwait(false);

    var reuse = await RefreshAsync(tokens.RefreshToken).ConfigureAwait(false);
    var latest = await RefreshAsync(renewed.Text("refresh_token")).ConfigureAwait(false);

    Assert.That(reuse.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    Assert.That(latest.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  public async Task ExpiredTokenIsRejectedAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);

    Clock.Advance(TimeSpan.FromDays(7));
    var response = await RefreshAsync(tokens.RefreshToken).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [TestCase("desconocido-0123456789")]
  [TestCase("")]
  [TestCase("%%% no es un token %%%")]
  public async Task UnknownTokenIsRejectedAsync(string token)
  {
    var response = await RefreshAsync(token).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    Assert.That(response.Title, Is.EqualTo("No autorizado"));
  }

  [Test]
  public async Task MissingTokenIsRejectedAsync()
  {
    var response = await PostJsonAsync("/refresh-token", "{}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  public async Task InactiveUserCannotRefreshAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    await SqlServerFixture.ExecuteAsync("UPDATE [sec].[Users] SET [IsActive] = 0", CancellationToken.None)
      .ConfigureAwait(false);

    var response = await RefreshAsync(tokens.RefreshToken).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  public async Task OnlyOneOfTwoSimultaneousRefreshesSucceedsAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);

    var responses = await Task.WhenAll(RefreshAsync(tokens.RefreshToken), RefreshAsync(tokens.RefreshToken))
      .ConfigureAwait(false);

    Assert.That(
      responses.Select(response => response.Status),
      Is.EquivalentTo([HttpStatusCode.OK, HttpStatusCode.Unauthorized]));
  }

  private async Task<ApiResponse> RefreshAsync(string token, string? forwardedFor = null) =>
    await PostAsync(
        "/refresh-token", new Dictionary<string, string> { ["refresh_token"] = token }, CancellationToken.None,
        forwardedFor: forwardedFor)
      .ConfigureAwait(false);
}
