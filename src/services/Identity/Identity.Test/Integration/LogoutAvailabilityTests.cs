using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU4")]
[Category("FR-024")]
public sealed class LogoutAvailabilityTests : ApiTestBase
{
  [Test]
  public async Task LogoutWithoutDatabaseIsUnavailableAsync()
  {
    var token = TokenForgery.Create(Guid.CreateVersion7(), Clock.GetUtcNow().UtcDateTime);

    var response = await SendWithoutDatabaseAsync(HttpMethod.Post, "/logout", CancellationToken.None, token: token)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
  }
}
