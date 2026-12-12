using System.Text;
using System.Text.Json;

namespace Addresses.Test.Integration;

public abstract class ApiTestBase
{
  protected const string BasePath = "/api/v1/addresses";

  private AddressesApiFactory _factory = null!;
  private HttpClient _client = null!;

  [OneTimeSetUp]
  public void StartApi()
  {
    _factory = new AddressesApiFactory();
    _client = _factory.CreateClient();
  }

  [OneTimeTearDown]
  public void StopApi()
  {
    _client.Dispose();
    _factory.Dispose();
  }

  protected async Task<ApiResponse> GetAsync(
    string path, CancellationToken cancellationToken, string? pagination = null, string? language = null) =>
    await SendAsync(_client, HttpMethod.Get, path, null, pagination, language, cancellationToken).ConfigureAwait(false);

  protected async Task<ApiResponse> PostAsync(
    string json, CancellationToken cancellationToken, string? language = null) =>
    await SendAsync(_client, HttpMethod.Post, string.Empty, json, null, language, cancellationToken)
      .ConfigureAwait(false);

  protected async Task<ApiResponse> PostAsync(
    object body, CancellationToken cancellationToken, string? language = null) =>
    await PostAsync(JsonSerializer.Serialize(body), cancellationToken, language).ConfigureAwait(false);

  protected static async Task<ApiResponse> SendWithoutDatabaseAsync(
    HttpMethod method, string path, CancellationToken cancellationToken, object? body = null, string? language = null)
  {
    using var factory = new AddressesApiFactory(AddressesApiFactory.UnreachableConnectionString);
    using var client = factory.CreateClient();
    var json = body is null ? null : JsonSerializer.Serialize(body);
    return await SendAsync(client, method, path, json, null, language, cancellationToken).ConfigureAwait(false);
  }

  private static async Task<ApiResponse> SendAsync(
    HttpClient client, HttpMethod method, string path, string? json, string? pagination, string? language,
    CancellationToken cancellationToken)
  {
    using var request = new HttpRequestMessage(method, $"{BasePath}{path}");
    if (json is not null)
    {
      request.Content = new StringContent(json, Encoding.UTF8, "application/json");
    }

    if (pagination is not null)
    {
      request.Headers.Add("X-Pagination", pagination);
    }

    if (language is not null)
    {
      request.Headers.Add("Accept-Language", language);
    }

    using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
    var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    var body = content.Length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(content);
    var paginationHeader = response.Headers.TryGetValues("X-Pagination", out var values) ? values.Single() : null;
    return new ApiResponse(response.StatusCode, body, paginationHeader, response.Headers.Location?.ToString());
  }
}
