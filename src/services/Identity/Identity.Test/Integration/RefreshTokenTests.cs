using System.Net;
using System.Text.Json;
using Identity.Domain.Repositories;
using Identity.Infrastructure.Repositories;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU3")]
public sealed class RefreshTokenTests : ApiTestBase
{
  private TokensResponse _tokens = null!;

  [SetUp]
  public async Task OpenSessionAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    _tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  [Category("CA06")]
  public async Task ReturnsANewPairAndRevokesTheUsedTokenAsync()
  {
    var response = await RefreshAsync(_tokens.RefreshToken, "10.3.0.1").ConfigureAwait(false);

    var stored = await RefreshTokensReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Text("refresh_token"), Is.Not.EqualTo(_tokens.RefreshToken));
      Assert.That(response.Text("token_type"), Is.EqualTo("Bearer"));
      Assert.That(response.Body.GetProperty("expires_in").GetInt32(), Is.EqualTo(600));
      Assert.That(stored.Select(token => token.RevokedAt is null), Is.EqualTo([false, true]));
      Assert.That(stored[1].CreatedByIp, Is.EqualTo("10.3.0.1"));
    });
  }

  [Test]
  [Category("CA06")]
  public async Task TheNewPairWorksAsync()
  {
    var renewed = await RefreshAsync(_tokens.RefreshToken).ConfigureAwait(false);

    var roles = await GetAsync("/roles", CancellationToken.None, renewed.Text("access_token")).ConfigureAwait(false);
    var second = await RefreshAsync(renewed.Text("refresh_token")).ConfigureAwait(false);

    Assert.That(roles.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(second.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  [Category("CA07")]
  public async Task ReusingATokenRevokesEverySessionOfTheUserAsync()
  {
    var otherSession = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    var renewed = await RefreshAsync(_tokens.RefreshToken).ConfigureAwait(false);

    var reuse = await RefreshAsync(_tokens.RefreshToken).ConfigureAwait(false);

    var stored = await RefreshTokensReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(reuse.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    Assert.That(stored.Select(token => token.RevokedAt), Is.All.Not.Null);
    foreach (var token in (string[])[renewed.Text("refresh_token"), otherSession.RefreshToken])
    {
      var response = await RefreshAsync(token).ConfigureAwait(false);
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
  }

  [Test]
  [Category("CA07")]
  public async Task ReusingATokenDoesNotAffectOtherUsersAsync()
  {
    await CreateUserAsync(CancellationToken.None, TestData.OtherEmail).ConfigureAwait(false);
    var other = await LoginAsync(CancellationToken.None, TestData.OtherEmail).ConfigureAwait(false);
    await RefreshAsync(_tokens.RefreshToken).ConfigureAwait(false);
    await RefreshAsync(_tokens.RefreshToken).ConfigureAwait(false);

    var response = await RefreshAsync(other.RefreshToken).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [TestCase(-1, HttpStatusCode.OK)]
  [TestCase(0, HttpStatusCode.Unauthorized)]
  [Category("FR-013")]
  public async Task TheTokenExpiresAfterSevenDaysAsync(int secondsFromExpiry, HttpStatusCode expected)
  {
    Clock.Advance(TimeSpan.FromDays(7) + TimeSpan.FromSeconds(secondsFromExpiry));

    var response = await RefreshAsync(_tokens.RefreshToken).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(expected));
  }

  [TestCase("""{"refresh_token":"desconocido-0123456789"}""")]
  [TestCase("""{"refresh_token":""}""")]
  [TestCase("{}")]
  public async Task UnknownOrEmptyTokensAreUnauthorizedAsync(string json)
  {
    var response = await PostJsonAsync("/refresh-token", json, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    Assert.That(response.Title, Is.EqualTo("No autorizado"));
  }

  [Test]
  public async Task AnInactiveUserCannotRefreshAsync()
  {
    await TestData.DeactivateAsync(TestData.Email, CancellationToken.None).ConfigureAwait(false);

    var response = await RefreshAsync(_tokens.RefreshToken).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }

  [Test]
  [Category("CA07")]
  public async Task OnlyOneOfTwoSimultaneousRefreshesSucceedsAndTheOtherCountsAsReuseAsync()
  {
    var meetingPoint = new MeetingPoint(2);
    using var factory = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
      services
        .AddScoped<RefreshTokenRepository>()
        .AddScoped<IRefreshTokenRepository>(provider => new SimultaneousRefreshTokenRepository(
          provider.GetRequiredService<RefreshTokenRepository>(), meetingPoint))));
    using var client = factory.CreateClient();
    var json = JsonSerializer.Serialize(TestData.RefreshRequest(_tokens.RefreshToken));

    var responses = await Task.WhenAll(RefreshAsync(), RefreshAsync()).ConfigureAwait(false);

    var stored = await RefreshTokensReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(
      responses.Select(response => response.Status),
      Is.EquivalentTo([HttpStatusCode.OK, HttpStatusCode.Unauthorized]));
    Assert.That(stored.Select(token => token.RevokedAt), Has.Exactly(2).Items.And.All.Not.Null);

    async Task<ApiResponse> RefreshAsync() =>
      await SendAsync(client, HttpMethod.Post, "/refresh-token", json, CancellationToken.None).ConfigureAwait(false);
  }
}
