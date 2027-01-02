using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace Gateway.Test;

[TestFixture]
public sealed class CorsTests : GatewayTestBase
{
  private const string AllowOrigin = "Access-Control-Allow-Origin";
  private const string UnknownOrigin = "http://localhost:4001";

  [TestCase("http://localhost:4000", "/api/v1/addresses/countries")]
  [TestCase("https://shop.example.com", "/api/v1/identity/users")]
  [TestCase("http://localhost:4000", "/api/v1/company/health")]
  [TestCase("http://localhost:4000", "/api/v1/unknown")]
  public async Task AnAllowedOriginReceivesItsOwnOriginAsync(string origin, string path)
  {
    using var response = await SendAsync(HttpMethod.Get, path, origin).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(ReadHeader(response, AllowOrigin), Is.EqualTo(origin));
      Assert.That(ReadHeader(response, "Access-Control-Expose-Headers"), Is.EqualTo("X-Pagination"));
      Assert.That(response.Headers.Vary, Does.Contain("Origin"));
    });
  }

  [Test]
  public async Task AnUnknownOriginDoesNotReceiveTheHeaderAsync()
  {
    using var response = await SendAsync(HttpMethod.Get, "/api/v1/addresses/countries", UnknownOrigin)
      .ConfigureAwait(false);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(ReadHeader(response, AllowOrigin), Is.Null);
  }

  [TestCase("GET", "/api/v1/addresses/countries")]
  [TestCase("POST", "/api/v1/company")]
  public async Task ThePreflightOfAnAllowedOriginAcceptsTheMethodAndTheHeadersAsync(string method, string path)
  {
    using var response = await SendPreflightAsync(method, path, "http://localhost:4000").ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
      Assert.That(ReadHeader(response, AllowOrigin), Is.EqualTo("http://localhost:4000"));
      Assert.That(ReadHeader(response, "Access-Control-Allow-Methods"), Is.EqualTo(method));
      Assert.That(
        ReadHeader(response, "Access-Control-Allow-Headers")?.Split(','),
        Is.EquivalentTo(["Authorization", "Content-Type", "Accept-Language", "X-Pagination"]));
    });
  }

  [Test]
  public async Task ThePreflightOfAnUnknownOriginDoesNotReceiveTheHeaderAsync()
  {
    using var response = await SendPreflightAsync("POST", "/api/v1/company", UnknownOrigin).ConfigureAwait(false);

    Assert.That(ReadHeader(response, AllowOrigin), Is.Null);
  }

  [TestCase("*")]
  [TestCase("localhost:4000")]
  [TestCase("http://localhost:4000;*")]
  public void AnInvalidOriginPreventsTheStart(string origins)
  {
    using var factory = Factory.WithWebHostBuilder(builder => builder.UseSetting("ALLOWED_ORIGINS", origins));

    Assert.That(() => factory.Server, Throws.InvalidOperationException.With.Message.Contains("ALLOWED_ORIGINS"));
  }

  private async Task<HttpResponseMessage> SendPreflightAsync(string method, string path, string origin)
  {
    using var request = new HttpRequestMessage(HttpMethod.Options, path);
    request.Headers.Add("Origin", origin);
    request.Headers.Add("Access-Control-Request-Method", method);
    request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type,accept-language,x-pagination");
    return await Client.SendAsync(request, CancellationToken.None).ConfigureAwait(false);
  }

  private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string origin)
  {
    using var request = new HttpRequestMessage(method, path);
    request.Headers.Add("Origin", origin);
    return await Client.SendAsync(request, CancellationToken.None).ConfigureAwait(false);
  }

  private static string? ReadHeader(HttpResponseMessage response, string name) =>
    response.Headers.TryGetValues(name, out var values) ? string.Join(',', values) : null;
}
