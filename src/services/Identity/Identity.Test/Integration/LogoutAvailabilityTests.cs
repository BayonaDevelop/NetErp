using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class LogoutAvailabilityTests
{
  [Test]
  public async Task ProtectedRequestWithoutDatabaseIsUnavailableAsync()
  {
    using var factory = new IdentityApiFactory(
      IdentityApiFactory.UnreachableConnectionString, IdentityApiFactory.TestSigningKey, "10");
    using var client = factory.CreateClient();
    var token = TokenForgery.Create(Guid.CreateVersion7(), factory.Clock.GetUtcNow().UtcDateTime);

    var response = await ApiTestBase.SendAsync(client, HttpMethod.Get, "/roles", null, CancellationToken.None, token).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
  }
}
