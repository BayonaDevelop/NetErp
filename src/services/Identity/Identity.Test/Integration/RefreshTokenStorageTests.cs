using System.Text.Json;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class RefreshTokenStorageTests : ApiTestBase
{
  [Test]
  public async Task OnlyTheHashOfTheTokenIsStoredAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);

    var stored = (await RefreshTokensReader.ReadAsync(CancellationToken.None).ConfigureAwait(false)).Single();

    var row = JsonSerializer.Serialize(stored);
    Assert.Multiple(() =>
    {
      Assert.That(stored.TokenHash, Is.Not.EqualTo(tokens.RefreshToken));
      Assert.That(stored.TokenHash, Has.Length.EqualTo(64));
      Assert.That(row, Does.Not.Contain(tokens.RefreshToken));
    });
  }
}
