using System.Diagnostics;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog.Extensions.Logging;

namespace Gateway.Test;

[TestFixture]
public sealed class GatewayRoutesTests : GatewayTestBase
{
  private const string UserId = "0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70";
  private const string Token = "Bearer eyJhbGciOiJIUzI1NiJ9.e30.firma";
  private const string CallerAddress = "1.2.3.4";
  private const string Pagination = """{"page":2}""";

  [TestCase("/api/v1/addresses/countries?name=mex")]
  [TestCase("/api/v1/addresses/7")]
  [TestCase("/api/v1/identity/users?company_id=1")]
  [TestCase($"/api/v1/identity/users/{UserId}")]
  [TestCase("/api/v1/identity/roles")]
  [TestCase("/api/v1/identity/health")]
  [TestCase("/api/v1/company/health")]
  public async Task ForwardsAQueryWithItsHeadersAsync(string path)
  {
    using var request = new HttpRequestMessage(HttpMethod.Get, path);
    request.Headers.TryAddWithoutValidation("Authorization", Token);
    request.Headers.Add("Accept-Language", "en-US");
    request.Headers.Add("X-Pagination", Pagination);
    request.Headers.Add("X-Forwarded-For", CallerAddress);

    using var response = await Client.SendAsync(request, CancellationToken.None).ConfigureAwait(false);

    var received = await ReadAsync(response).ConfigureAwait(false);
    Assert.Multiple(() =>
    {
      Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(received.Method, Is.EqualTo("GET"));
      Assert.That(received.PathAndQuery, Is.EqualTo(path));
      Assert.That(received.Authorization, Is.EqualTo(Token));
      Assert.That(received.AcceptLanguage, Is.EqualTo("en-US"));
      Assert.That(received.Pagination, Is.EqualTo(Pagination));
      Assert.That(received.ForwardedFor, Does.Not.Contain(CallerAddress));
      Assert.That(response.Headers.GetValues("X-Pagination"), Is.EqualTo([ApiStub.PaginationResponse]));
    });
  }

  [TestCase("/api/v1/addresses")]
  [TestCase("/api/v1/identity/users")]
  [TestCase("/api/v1/identity/login")]
  [TestCase("/api/v1/identity/refresh-token")]
  [TestCase("/api/v1/identity/logout")]
  [TestCase("/api/v1/company")]
  public async Task ForwardsACommandWithItsBodyAsync(string path)
  {
    const string json = """{"name":"Peña"}""";
    using var request = new HttpRequestMessage(HttpMethod.Post, path);
    request.Content = new StringContent(json, Encoding.UTF8, "application/json");
    request.Headers.Add("X-Forwarded-For", CallerAddress);

    using var response = await Client.SendAsync(request, CancellationToken.None).ConfigureAwait(false);

    var received = await ReadAsync(response).ConfigureAwait(false);
    Assert.Multiple(() =>
    {
      Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
      Assert.That(response.Headers.Location?.ToString(), Is.EqualTo("/api/v1/addresses/7"));
      Assert.That(received.Method, Is.EqualTo("POST"));
      Assert.That(received.PathAndQuery, Is.EqualTo(path));
      Assert.That(received.Body, Is.EqualTo(json));
      Assert.That(received.ForwardedFor, Does.Not.Contain(CallerAddress));
    });
  }

  [TestCase("/openapi/addresses/v1.json")]
  [TestCase("/openapi/identity/v1.json")]
  [TestCase("/openapi/company/v1.json")]
  public async Task PublishesTheOpenApiDocumentOfEachApiAsync(string path)
  {
    using var response = await Client.GetAsync(path, CancellationToken.None).ConfigureAwait(false);

    var received = await ReadAsync(response).ConfigureAwait(false);
    Assert.That(received.PathAndQuery, Is.EqualTo("/openapi/v1.json"));
  }

  [TestCase("/")]
  [TestCase("/api/v2/addresses/countries")]
  [TestCase("/api/v1/addresses/countries/7")]
  [TestCase("/api/v1/identity/unknown")]
  [TestCase("/api/v1/company/7")]
  public async Task AnUnregisteredRouteIsNotFoundAsync(string path)
  {
    using var response = await Client.GetAsync(path, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
  }

  [TestCase("DELETE", "/api/v1/addresses/7")]
  [TestCase("GET", "/api/v1/identity/login")]
  [TestCase("DELETE", "/api/v1/identity/users/0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70")]
  [TestCase("GET", "/api/v1/company")]
  public async Task AnUnregisteredMethodIsNotAllowedAsync(string method, string path)
  {
    using var request = new HttpRequestMessage(HttpMethod.Parse(method), path);

    using var response = await Client.SendAsync(request, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.MethodNotAllowed));
  }

  [Test]
  public void OnlyListensOnHttps()
  {
    var urls = Factory.Services.GetRequiredService<IConfiguration>()
      .GetSection("Kestrel:Endpoints")
      .GetChildren()
      .Select(endpoint => endpoint["Url"]);

    Assert.That(urls, Is.EqualTo(["https://*:8443"]));
  }

  [Test]
  public void RegistersTelemetry()
  {
    Assert.That(Factory.Services.GetService<TracerProvider>(), Is.Not.Null);
    Assert.That(Factory.Services.GetService<MeterProvider>(), Is.Not.Null);
  }

  [Test]
  public void SendsItsLogsOnlyThroughSerilog()
  {
    Assert.That(
      Factory.Services.GetServices<ILoggerProvider>(),
      Has.Exactly(1).Items.And.All.TypeOf<SerilogLoggerProvider>());
  }

  [TestCase("Gateway")]
  [TestCase("Microsoft.AspNetCore.Routing")]
  [TestCase("Microsoft.EntityFrameworkCore.Database.Command")]
  [TestCase("Yarp.ReverseProxy.Forwarder")]
  public void LogsEveryLevelInDevelopment(string category)
  {
    using var development = Factory.WithWebHostBuilder(
      builder => builder.UseEnvironment(Environments.Development));
    var logger = development.Services.GetRequiredService<ILoggerFactory>().CreateLogger(category);

    Assert.That(logger.IsEnabled(LogLevel.Trace), Is.True);
  }

  [Test]
  public void RecordsEveryTraceInDevelopment()
  {
    using var development = Factory.WithWebHostBuilder(
      builder => builder.UseEnvironment(Environments.Development));
    development.Services.GetRequiredService<TracerProvider>();
    var notSampledCaller = new ActivityContext(
      ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.None, isRemote: true);
    using var source = new ActivitySource("Wolverine");

    using var activity = source.StartActivity("test", ActivityKind.Server, notSampledCaller);

    Assert.That(activity?.Recorded, Is.True);
  }

  private static async Task<ReceivedRequest> ReadAsync(HttpResponseMessage response) =>
    (await response.Content.ReadFromJsonAsync<ReceivedRequest>(CancellationToken.None).ConfigureAwait(false))!;
}
