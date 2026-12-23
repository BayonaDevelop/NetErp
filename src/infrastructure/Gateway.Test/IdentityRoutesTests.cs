namespace Gateway.Test;

[TestFixture]
public sealed class IdentityRoutesTests : GatewayTestBase
{
  [TestCase("POST", "/api/v1/identity/users")]
  [TestCase("POST", "/api/v1/identity/login")]
  [TestCase("POST", "/api/v1/identity/refresh-token")]
  [TestCase("POST", "/api/v1/identity/logout")]
  [TestCase("GET", "/api/v1/identity/users?company_id=1")]
  [TestCase("GET", "/api/v1/identity/roles")]
  public async Task DiscardsTheAddressSentByTheCallerAsync(string method, string path)
  {
    using var request = new HttpRequestMessage(HttpMethod.Parse(method), path);
    request.Headers.Add("X-Forwarded-For", "1.2.3.4");

    using var response = await Client.SendAsync(request, CancellationToken.None).ConfigureAwait(false);

    var received = await response.Content.ReadFromJsonAsync<ReceivedRequest>(CancellationToken.None)
      .ConfigureAwait(false);
    Assert.That(received!.ForwardedFor, Does.Not.Contain("1.2.3.4"));
  }
}
