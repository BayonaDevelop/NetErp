using System.Net;
using System.Security.Cryptography;

namespace Identity.Test.Integration;

/// <summary>
/// Comprueba que HU4 a HU7 rechazan cualquier token que no sea válido y vigente.
/// </summary>
[TestFixture]
[Category("FR-019")]
[Category("SC-005")]
public sealed class ProtectedEndpointsTests : ApiTestBase
{
  private const string AnyUserId = "0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70";

  private static readonly string[] Endpoints =
    ["POST /logout", "GET /users?company_id=1", $"GET /users/{AnyUserId}", "GET /roles"];

  private static readonly string[] TokensRejectedByEveryEndpoint = ["missing", "tampered", "expired", "logged-out"];

  private static readonly string[] OtherInvalidTokens =
    ["malformed", "other-key", "other-issuer", "other-audience", "unknown-user", "without-user"];

  private static readonly TestCaseData[] InvalidRequests =
  [
    .. from endpoint in Endpoints
       from tokenKind in TokensRejectedByEveryEndpoint
       select new TestCaseData(endpoint, tokenKind),
    .. OtherInvalidTokens.Select(tokenKind => new TestCaseData("GET /roles", tokenKind))
  ];

  [TestCaseSource(nameof(InvalidRequests))]
  [Category("CA10")]
  public async Task RejectsInvalidTokensWithoutReturningDataAsync(string endpoint, string tokenKind)
  {
    var userId = await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    var token = await CreateInvalidTokenAsync(tokenKind, userId).ConfigureAwait(false);

    var response = await SendAsync(endpoint, token).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
      Assert.That(response.Title, Is.EqualTo("No autorizado"));
      Assert.That(response.Body.GetRawText(), Does.Not.Contain(TestData.Email).And.Not.Contain(TestData.SellerRoleName));
    });
  }

  [TestCase(-1, HttpStatusCode.OK)]
  [TestCase(0, HttpStatusCode.Unauthorized)]
  [Category("FR-008")]
  [Category("SC-002")]
  public async Task TheTokenStopsWorkingWhenItExpiresAsync(int secondsFromExpiry, HttpStatusCode expected)
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(secondsFromExpiry));

    var response = await GetAsync("/roles", CancellationToken.None, token).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(expected));
  }

  [Test]
  public async Task TheTokenOfADeactivatedUserWorksUntilItExpiresAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);
    await TestData.DeactivateAsync(TestData.Email, CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync("/roles", CancellationToken.None, token).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  private async Task<string?> CreateInvalidTokenAsync(string kind, Guid userId)
  {
    var now = Clock.GetUtcNow().UtcDateTime;
    return kind switch
    {
      "missing" => null,
      "malformed" => "no-es-un-token",
      "tampered" => TokenReader.Tamper(TokenForgery.Create(userId, now)),
      "expired" => TokenForgery.Create(userId, now.AddMinutes(-10)),
      "logged-out" => await CreateLoggedOutTokenAsync().ConfigureAwait(false),
      "other-key" => TokenForgery.Create(
        userId, now, signingKey: Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))),
      "other-issuer" => TokenForgery.Create(userId, now, issuer: "otro-emisor"),
      "other-audience" => TokenForgery.Create(userId, now, audience: "otra-audiencia"),
      "unknown-user" => TokenForgery.Create(Guid.CreateVersion7(), now),
      "without-user" => TokenForgery.Create(userId, now, subject: "no-es-un-usuario"),
      _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
  }

  private async Task<string> CreateLoggedOutTokenAsync()
  {
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    await LogoutAsync(tokens.AccessToken).ConfigureAwait(false);
    return tokens.AccessToken;
  }

  private async Task<ApiResponse> SendAsync(string endpoint, string? token)
  {
    var parts = endpoint.Split(' ');
    return string.Compare(parts[0], "POST", StringComparison.Ordinal) == 0
      ? await PostAsync(parts[1], null, CancellationToken.None, token).ConfigureAwait(false)
      : await GetAsync(parts[1], CancellationToken.None, token).ConfigureAwait(false);
  }
}
