using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class ServiceUnavailableTests
{
  private IdentityApiFactory _factory = null!;
  private HttpClient _client = null!;

  [OneTimeSetUp]
  public void StartApi()
  {
    _factory = new IdentityApiFactory(
      IdentityApiFactory.UnreachableConnectionString, IdentityApiFactory.TestSigningKey, "10");
    _client = _factory.CreateClient();
  }

  [OneTimeTearDown]
  public void StopApi()
  {
    _client.Dispose();
    _factory.Dispose();
  }

  [TestCase("/users", """{"email":"ana@empresa.mx","password":"Secreta123","company_id":1,"role_id":2}""")]
  [TestCase("/login", """{"email":"ana@empresa.mx","password":"Secreta123","company_id":1}""")]
  [TestCase("/refresh-token", """{"refresh_token":"abc"}""")]
  public async Task CommandsAreUnavailableWithoutDatabaseAsync(string path, string json)
  {
    var response = await ApiTestBase.SendAsync(_client, HttpMethod.Post, path, json, CancellationToken.None)
      .ConfigureAwait(false);

    AssertUnavailable(response, "Servicio no disponible");
  }

  [TestCase("/roles")]
  [TestCase("/users/0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70")]
  [TestCase("/users?company_id=1")]
  public async Task QueriesAreUnavailableWithoutDatabaseAsync(string path)
  {
    var token = TokenForgery.Create(Guid.CreateVersion7(), _factory.Clock.GetUtcNow().UtcDateTime);

    var response = await ApiTestBase.SendAsync(
        _client, HttpMethod.Get, path, null, CancellationToken.None, token, language: "en-US")
      .ConfigureAwait(false);

    AssertUnavailable(response, "Service unavailable");
  }

  private static void AssertUnavailable(ApiResponse response, string title)
  {
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
    Assert.That(response.Title, Is.EqualTo(title));
  }
}
