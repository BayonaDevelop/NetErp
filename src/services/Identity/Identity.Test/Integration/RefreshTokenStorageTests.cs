using System.Text.Json;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU3")]
[Category("FR-013")]
public sealed class RefreshTokenStorageTests : ApiTestBase
{
  [Test]
  public async Task OnlyTheHashOfTheTokenIsStoredAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);

    var stored = (await RefreshTokensReader.ReadAsync(CancellationToken.None).ConfigureAwait(false)).Single();

    Assert.Multiple(() =>
    {
      Assert.That(JsonSerializer.Serialize(stored), Does.Not.Contain(tokens.RefreshToken));
      Assert.That(stored.TokenHash, Does.Match("^[0-9A-Fa-f]{64}$"));
      Assert.That(stored.ExpiresAt - stored.CreatedAt, Is.EqualTo(TimeSpan.FromDays(7)));
    });
  }
}
