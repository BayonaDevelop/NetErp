using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gateway.Test;

[TestFixture]
public sealed class IdentityRoutesTests
{
  private const string Token = "Bearer eyJhbGciOiJIUzI1NiJ9.e30.firma";

  private AddressesApiStub _identityApi = null!;
  private WebApplicationFactory<Program> _factory = null!;
  private HttpClient _client = null!;

  [OneTimeSetUp]
  public async Task StartAsync()
  {
    _identityApi = await AddressesApiStub.StartAsync(CancellationToken.None).ConfigureAwait(false);
    _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
      builder.UseEnvironment("Testing");
      builder.UseSetting("ReverseProxy:Clusters:identity:Destinations:api:Address", _identityApi.Address);
    });
    _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
  }

  [OneTimeTearDown]
  public async Task StopAsync()
  {
    _client.Dispose();
    await _factory.DisposeAsync().ConfigureAwait(false);
    await _identityApi.DisposeAsync().ConfigureAwait(false);
  }

  [TestCase("/api/v1/identity/roles", "/api/v1/identity/roles")]
  [TestCase("/api/v1/identity/users?company_id=1", "/api/v1/identity/users?company_id=1")]
  [TestCase("/api/v1/identity/users/7", "/api/v1/identity/users/7")]
  [TestCase("/api/v1/identity/health", "/api/v1/identity/health")]
  [TestCase("/openapi/identity/v1.json", "/openapi/v1.json")]
  public async Task ForwardsTheRequestWithItsTokenAsync(string path, string expected)
  {
    using var request = new HttpRequestMessage(HttpMethod.Get, path);
    request.Headers.TryAddWithoutValidation("Authorization", Token);
    request.Headers.Add("Accept-Language", "en-US");

    using var response = await _client.SendAsync(request, CancellationToken.None).ConfigureAwait(false);

    var received = await ReadAsync(response).ConfigureAwait(false);
    Assert.Multiple(() =>
    {
      Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(received.PathAndQuery, Is.EqualTo(expected));
      Assert.That(received.Authorization, Is.EqualTo(Token));
      Assert.That(received.AcceptLanguage, Is.EqualTo("en-US"));
    });
  }

  [Test]
  public async Task ForwardsTheLoginBodyAsync()
  {
    using var response = await _client
      .PostAsJsonAsync("/api/v1/identity/login", new { email = "ana@empresa.mx" }, CancellationToken.None)
      .ConfigureAwait(false);

    var received = await ReadAsync(response).ConfigureAwait(false);
    Assert.That(received.Method, Is.EqualTo("POST"));
    Assert.That(received.Body, Does.Contain("ana@empresa.mx"));
  }

  [TestCase("/api/v1/identity/login")]
  [TestCase("/api/v1/identity/users")]
  [TestCase("/api/v1/identity/refresh-token")]
  [TestCase("/api/v1/identity/logout")]
  public async Task ReplacesTheForwardedForSentByTheCallerAsync(string path)
  {
    using var request = new HttpRequestMessage(HttpMethod.Post, path);
    request.Headers.Add("X-Forwarded-For", "1.2.3.4");

    using var response = await _client.SendAsync(request, CancellationToken.None).ConfigureAwait(false);

    var received = await ReadAsync(response).ConfigureAwait(false);
    Assert.That(received.ForwardedFor, Does.Not.Contain("1.2.3.4"));
  }

  [TestCase("/api/v1/identity/unknown")]
  [TestCase("/api/v1/identity/users/7/roles")]
  public async Task UnregisteredRoutesAreNotFoundAsync(string path)
  {
    using var response = await _client.GetAsync(path, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
  }

  [Test]
  public void PublishesTheIdentityDocument()
  {
    var documents = _factory.Services
      .GetRequiredService<IConfiguration>()
      .GetSection("ApiDocuments")
      .GetChildren()
      .Select(document => (document["Name"], document["Title"], document["Url"]));

    Assert.That(documents, Does.Contain(("identity-v1", "Identity v1", "/openapi/identity/v1.json")));
  }

  private static async Task<ReceivedRequest> ReadAsync(HttpResponseMessage response) =>
    (await response.Content.ReadFromJsonAsync<ReceivedRequest>(CancellationToken.None).ConfigureAwait(false))!;
}
