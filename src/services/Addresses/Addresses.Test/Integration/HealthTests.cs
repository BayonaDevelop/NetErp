using System.Net;
using System.Text.Json;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class HealthTests : ApiTestBase
{
  [Test]
  public async Task HealthIsOkWhenTheDatabaseIsAvailableAsync()
  {
    var response = await GetAsync("/health", CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(ReadStatus(response.Body), Is.EqualTo("Healthy"));
      Assert.That(ReadChecks(response.Body), Is.EquivalentTo(["self:Healthy", "database:Healthy"]));
    });
  }

  [Test]
  public async Task HealthIsUnavailableWhenTheDatabaseIsNotReachableAsync()
  {
    var response = await SendWithoutDatabaseAsync(HttpMethod.Get, "/health", CancellationToken.None)
      .ConfigureAwait(false);

    var raw = response.Body.GetRawText();
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
      Assert.That(ReadStatus(response.Body), Is.EqualTo("Unhealthy"));
      Assert.That(ReadChecks(response.Body), Is.EquivalentTo(["self:Healthy", "database:Unhealthy"]));
      Assert.That(raw, Does.Not.Contain("127.0.0.1"));
      Assert.That(raw, Does.Not.Contain("Password"));
      Assert.That(raw, Does.Not.Contain("exception").IgnoreCase);
      Assert.That(raw, Does.Not.Contain("description").IgnoreCase);
    });
  }

  private static string? ReadStatus(JsonElement body) => body.GetProperty("status").GetString();

  private static IEnumerable<string> ReadChecks(JsonElement body) =>
    body.GetProperty("checks").EnumerateArray()
      .Select(check => $"{check.GetProperty("name").GetString()}:{check.GetProperty("status").GetString()}");
}
