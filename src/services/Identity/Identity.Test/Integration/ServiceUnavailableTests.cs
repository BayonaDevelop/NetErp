using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
[Category("FR-024")]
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

  [TestCase("POST", "/users", """{"email":"ana@empresa.mx","password":"Secreta123","company_id":1,"role_id":2}""")]
  [TestCase("POST", "/login", """{"email":"ana@empresa.mx","password":"Secreta123","company_id":1}""")]
  [TestCase("POST", "/refresh-token", """{"refresh_token":"abc"}""")]
  [TestCase("GET", "/users?company_id=1", null)]
  [TestCase("GET", "/users/0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70", null)]
  [TestCase("GET", "/roles", null)]
  public async Task EveryOperationIsUnavailableWithoutTheDatabaseAsync(string method, string path, string? json)
  {
    var token = TokenForgery.Create(Guid.CreateVersion7(), _factory.Clock.GetUtcNow().UtcDateTime);

    var spanish = await SendAsync(null).ConfigureAwait(false);
    var english = await SendAsync("en-US").ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(spanish.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
      Assert.That(spanish.Title, Is.EqualTo("Servicio no disponible"));
      Assert.That(english.Title, Is.EqualTo("Service unavailable"));
    });

    async Task<ApiResponse> SendAsync(string? language) =>
      await ApiTestBase.SendAsync(
          _client, HttpMethod.Parse(method), path, json, CancellationToken.None, token, language: language)
        .ConfigureAwait(false);
  }
}
