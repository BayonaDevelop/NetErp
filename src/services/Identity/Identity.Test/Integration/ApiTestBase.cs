using System.Net;
using System.Text;
using System.Text.Json;

namespace Identity.Test.Integration;

public abstract class ApiTestBase
{
  protected const string BasePath = "/api/v1/identity";

  private HttpClient _client = null!;

  protected IdentityApiFactory Factory { get; private set; } = null!;

  protected MutableTimeProvider Clock => Factory.Clock;

  [OneTimeSetUp]
  public void StartApi()
  {
    Factory = CreateFactory();
    _client = Factory.CreateClient();
  }

  [OneTimeTearDown]
  public void StopApi()
  {
    _client.Dispose();
    Factory.Dispose();
  }

  [SetUp]
  public async Task ResetDataAsync() => await TestData.ResetAsync(CancellationToken.None).ConfigureAwait(false);

  protected virtual IdentityApiFactory CreateFactory() => new();

  protected async Task<ApiResponse> GetAsync(
    string path, CancellationToken cancellationToken, string? token = null, string? pagination = null,
    string? language = null) =>
    await SendAsync(_client, HttpMethod.Get, path, null, cancellationToken, token, pagination, language)
      .ConfigureAwait(false);

  protected async Task<ApiResponse> PostAsync(
    string path, object? body, CancellationToken cancellationToken, string? token = null, string? language = null,
    string? forwardedFor = null) =>
    await SendAsync(
        _client, HttpMethod.Post, path, body is null ? null : Serialize(body), cancellationToken, token, null,
        language, forwardedFor)
      .ConfigureAwait(false);

  protected async Task<ApiResponse> PostJsonAsync(
    string path, string json, CancellationToken cancellationToken, string? language = null) =>
    await SendAsync(_client, HttpMethod.Post, path, json, cancellationToken, null, null, language)
      .ConfigureAwait(false);

  protected async Task<Guid> CreateUserAsync(
    CancellationToken cancellationToken, string email = TestData.Email, long companyId = TestData.CompanyId,
    int roleId = TestData.SellerRoleId)
  {
    var response = await PostAsync(
        "/users", TestData.NewUser(email, companyId: companyId, roleId: roleId), cancellationToken)
      .ConfigureAwait(false);
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created), response.Body.ToString());
    return response.Body.GetProperty("id").GetGuid();
  }

  protected async Task<TokensResponse> LoginAsync(
    CancellationToken cancellationToken, string email = TestData.Email, long companyId = TestData.CompanyId)
  {
    var response = await PostAsync("/login", TestData.Credentials(email, companyId: companyId), cancellationToken)
      .ConfigureAwait(false);
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK), response.Body.ToString());
    return new TokensResponse(response.Text("access_token"), response.Text("refresh_token"));
  }

  protected async Task<string> CreateUserAndLoginAsync(CancellationToken cancellationToken)
  {
    await CreateUserAsync(cancellationToken).ConfigureAwait(false);
    var tokens = await LoginAsync(cancellationToken).ConfigureAwait(false);
    return tokens.AccessToken;
  }

  protected async Task<ApiResponse> RefreshAsync(string token, string? forwardedFor = null) =>
    await PostAsync("/refresh-token", TestData.RefreshRequest(token), CancellationToken.None, forwardedFor: forwardedFor)
      .ConfigureAwait(false);

  protected async Task<ApiResponse> LogoutAsync(string? token) =>
    await PostAsync("/logout", null, CancellationToken.None, token).ConfigureAwait(false);

  protected static async Task<ApiResponse> SendWithoutDatabaseAsync(
    HttpMethod method, string path, CancellationToken cancellationToken, object? body = null,
    string? token = null, string? language = null)
  {
    using var factory = new IdentityApiFactory(
      IdentityApiFactory.UnreachableConnectionString, IdentityApiFactory.TestSigningKey, "10");
    using var client = factory.CreateClient();
    var json = body is null ? null : Serialize(body);
    return await SendAsync(client, method, path, json, cancellationToken, token, null, language)
      .ConfigureAwait(false);
  }

  internal static async Task<ApiResponse> SendAsync(
    HttpClient client, HttpMethod method, string path, string? json, CancellationToken cancellationToken,
    string? token = null, string? pagination = null, string? language = null, string? forwardedFor = null)
  {
    using var request = new HttpRequestMessage(method, $"{BasePath}{path}");
    if (json is not null)
    {
      request.Content = new StringContent(json, Encoding.UTF8, "application/json");
    }

    AddHeader(request, "Authorization", token is null ? null : $"Bearer {token}");
    AddHeader(request, "X-Pagination", pagination);
    AddHeader(request, "Accept-Language", language);
    AddHeader(request, "X-Forwarded-For", forwardedFor);

    using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
    var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    var body = content.Length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(content);
    var paginationHeader = response.Headers.TryGetValues("X-Pagination", out var values) ? values.Single() : null;
    return new ApiResponse(response.StatusCode, body, paginationHeader, response.Headers.Location?.ToString());
  }

  private static string Serialize(object body) => body as string ?? JsonSerializer.Serialize(body);

  private static void AddHeader(HttpRequestMessage request, string name, string? value)
  {
    if (value is not null)
    {
      request.Headers.TryAddWithoutValidation(name, value);
    }
  }
}
