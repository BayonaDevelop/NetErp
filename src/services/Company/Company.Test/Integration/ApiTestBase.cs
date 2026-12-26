using System.Net;
using System.Text;
using System.Text.Json;

namespace Company.Test.Integration;

public abstract class ApiTestBase
{
  protected const string BasePath = "/api/v1/company";

  private HttpClient _client = null!;

  protected CompanyApiFactory Factory { get; private set; } = null!;

  protected FakeBus Bus => Factory.Bus;

  protected MutableTimeProvider Clock => Factory.Clock;

  [OneTimeSetUp]
  public void StartApi()
  {
    Factory = new CompanyApiFactory();
    _client = Factory.CreateClient();
  }

  [OneTimeTearDown]
  public void StopApi()
  {
    _client.Dispose();
    Factory.Dispose();
  }

  [SetUp]
  public async Task ResetAsync()
  {
    Bus.Reset();
    await TestData.ResetAsync(CancellationToken.None).ConfigureAwait(false);
  }

  protected async Task<ApiResponse> GetAsync(string path, CancellationToken cancellationToken) =>
    await SendAsync(_client, HttpMethod.Get, path, null, cancellationToken).ConfigureAwait(false);

  protected async Task<ApiResponse> RegisterAsync(
    object company, CancellationToken cancellationToken, string? language = null) =>
    await SendAsync(_client, HttpMethod.Post, string.Empty, company, cancellationToken, language)
      .ConfigureAwait(false);

  protected static async Task AssertNothingWasSavedAsync()
  {
    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(companies, Is.Empty);
  }

  protected static void AssertProblem(ApiResponse response, HttpStatusCode status, string title)
  {
    Assert.That(response.Status, Is.EqualTo(status), response.Body.ToString());
    Assert.That(response.Title, Is.EqualTo(title));
  }

  internal static async Task<ApiResponse> SendAsync(
    HttpClient client, HttpMethod method, string path, object? body, CancellationToken cancellationToken,
    string? language = null)
  {
    using var request = new HttpRequestMessage(method, $"{BasePath}{path}");
    if (body is not null)
    {
      request.Content = new StringContent(
        body as string ?? JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
    }

    if (language is not null)
    {
      request.Headers.Add("Accept-Language", language);
    }

    using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
    var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    return new ApiResponse(response.StatusCode, content.Length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(content));
  }
}
