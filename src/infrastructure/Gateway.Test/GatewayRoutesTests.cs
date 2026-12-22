using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Trace;

namespace Gateway.Test;

[TestFixture]
public sealed class GatewayRoutesTests
{
  private AddressesApiStub _addressesApi = null!;
  private WebApplicationFactory<Program> _factory = null!;
  private HttpClient _client = null!;

  [OneTimeSetUp]
  public async Task StartAsync()
  {
    _addressesApi = await AddressesApiStub.StartAsync(CancellationToken.None).ConfigureAwait(false);
    _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
      builder.UseEnvironment("Testing");
      builder.UseSetting("ReverseProxy:Clusters:addresses:Destinations:api:Address", _addressesApi.Address);
    });
    _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
  }

  [OneTimeTearDown]
  public async Task StopAsync()
  {
    _client.Dispose();
    await _factory.DisposeAsync().ConfigureAwait(false);
    await _addressesApi.DisposeAsync().ConfigureAwait(false);
  }

  [TestCase("/api/v1/addresses/countries?name=mex", "/api/v1/addresses/countries?name=mex")]
  [TestCase("/api/v1/addresses/7", "/api/v1/addresses/7")]
  [TestCase("/api/v1/addresses/health", "/api/v1/addresses/health")]
  [TestCase("/openapi/addresses/v1.json", "/openapi/v1.json")]
  public async Task ForwardsTheRequestAsync(string path, string expected)
  {
    using var request = new HttpRequestMessage(HttpMethod.Get, path);
    request.Headers.Add("Accept-Language", "en-US");
    request.Headers.Add("X-Pagination", """{"page": 2}""");

    using var response = await _client.SendAsync(request, CancellationToken.None).ConfigureAwait(false);

    var received = await ReadAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.Multiple(() =>
    {
      Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(received.PathAndQuery, Is.EqualTo(expected));
      Assert.That(received.AcceptLanguage, Is.EqualTo("en-US"));
      Assert.That(received.Pagination, Is.EqualTo("""{"page": 2}"""));
      Assert.That(
        response.Headers.GetValues("X-Pagination"), Is.EqualTo([AddressesApiStub.PaginationResponse]));
    });
  }

  [Test]
  public async Task ForwardsTheBodyAndTheLocationAsync()
  {
    using var content = new StringContent("""{"zip_code":"44160"}""", Encoding.UTF8, "application/json");

    using var response = await _client
      .PostAsync("/api/v1/addresses", content, CancellationToken.None)
      .ConfigureAwait(false);

    var received = await ReadAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.Multiple(() =>
    {
      Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
      Assert.That(response.Headers.Location!.ToString(), Is.EqualTo("/api/v1/addresses/7"));
      Assert.That(received.Method, Is.EqualTo("POST"));
      Assert.That(received.Body, Is.EqualTo("""{"zip_code":"44160"}"""));
    });
  }

  [TestCase("/swagger/index.html")]
  [TestCase("/scalar/")]
  public async Task PublishesTheDocumentationAsync(string path)
  {
    using var response = await _client.GetAsync(path, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Content.Headers.ContentType!.MediaType, Is.EqualTo("text/html"));
  }

  [TestCase("/swagger")]
  [TestCase("/scalar")]
  public async Task DocumentationIsReachableFromItsShortPathAsync(string path)
  {
    using var client = _factory.CreateClient();

    using var response = await client.GetAsync(path, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
  }

  [TestCase("/")]
  [TestCase("/openapi/v1.json")]
  [TestCase("/api/v1/business/customers")]
  [TestCase("/api/v2/addresses/countries")]
  [TestCase("/api/v1/addresses/countries/7")]
  public async Task UnknownRoutesAreNotFoundAsync(string path)
  {
    using var response = await _client.GetAsync(path, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
  }

  [Test]
  public async Task UnregisteredMethodsAreNotAllowedAsync()
  {
    using var response = await _client
      .DeleteAsync("/api/v1/addresses/7", CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.MethodNotAllowed));
  }

  [Test]
  public void OnlyListensOnHttps()
  {
    var endpoints = _factory.Services
      .GetRequiredService<IConfiguration>()
      .GetSection("Kestrel:Endpoints")
      .GetChildren()
      .Select(endpoint => endpoint["Url"]);

    Assert.That(endpoints, Is.EqualTo(["https://*:8443"]));
  }

  [Test]
  public void RegistersTelemetry()
  {
    Assert.That(_factory.Services.GetService<TracerProvider>(), Is.Not.Null);
  }

  private static async Task<ReceivedRequest> ReadAsync(
    HttpResponseMessage response, CancellationToken cancellationToken) =>
    (await response.Content
      .ReadFromJsonAsync<ReceivedRequest>(cancellationToken)
      .ConfigureAwait(false))!;
}
