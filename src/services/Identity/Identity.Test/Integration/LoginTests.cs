using System.Net;
using System.Text.Json;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU2")]
public sealed class LoginTests : ApiTestBase
{
  private const string UnknownEmail = "nadie@empresa.mx";

  [Test]
  [Category("CA04")]
  public async Task ReturnsBothTokensAndTheLifetimeAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await PostAsync("/login", TestData.Credentials(), CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Text("token_type"), Is.EqualTo("Bearer"));
      Assert.That(response.Body.GetProperty("expires_in").GetInt32(), Is.EqualTo(600));
      Assert.That(response.Text("refresh_token"), Is.Not.Empty);
      Assert.That(TokenReader.Read(response.Text("access_token")).Alg, Is.EqualTo("HS256"));
    });
  }

  [Test]
  [Category("FR-009")]
  public async Task TheTokenIdentifiesTheUserItsCompanyAndItsRoleAsync()
  {
    var userId = await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);

    var token = TokenReader.Read(tokens.AccessToken);
    var payload = TokenReader.PayloadJson(tokens.AccessToken);
    Assert.Multiple(() =>
    {
      Assert.That(token.Subject, Is.EqualTo($"{userId}"));
      Assert.That(token.Issuer, Is.EqualTo("neterp-identity"));
      Assert.That(token.Audiences, Is.EqualTo(["neterp"]));
      Assert.That(token.Id, Is.Not.Empty);
      Assert.That(payload.GetProperty("company_id").GetInt64(), Is.EqualTo(TestData.CompanyId));
      Assert.That(payload.GetProperty("role").GetString(), Is.EqualTo(TestData.SellerRoleName));
      Assert.That(payload.GetRawText(), Does.Not.Contain(TestData.Email));
    });
  }

  [TestCase(null, 600)]
  [TestCase("1", 60)]
  [TestCase("1440", 86400)]
  [Category("FR-007")]
  public async Task TheLifetimeComesFromTokenTimeOutAsync(string? tokenTimeOut, int seconds)
  {
    using var factory = new IdentityApiFactory(
      SqlServerFixture.ConnectionString, IdentityApiFactory.TestSigningKey, tokenTimeOut);
    using var client = factory.CreateClient();
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await SendAsync(
        client, HttpMethod.Post, "/login", JsonSerializer.Serialize(TestData.Credentials()), CancellationToken.None)
      .ConfigureAwait(false);

    var payload = TokenReader.PayloadJson(response.Text("access_token"));
    var lifetime = payload.GetProperty("exp").GetInt64() - payload.GetProperty("iat").GetInt64();
    Assert.That(response.Body.GetProperty("expires_in").GetInt32(), Is.EqualTo(seconds));
    Assert.That(lifetime, Is.EqualTo(seconds));
  }

  [Test]
  [Category("FR-012")]
  public async Task EveryFailureLooksTheSameAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    await CreateUserAsync(CancellationToken.None, TestData.OtherEmail).ConfigureAwait(false);
    await TestData.DeactivateAsync(TestData.OtherEmail, CancellationToken.None).ConfigureAwait(false);
    object[] rejected =
    [
      TestData.Credentials(password: TestData.WrongPassword),
      TestData.Credentials(UnknownEmail),
      TestData.Credentials(companyId: TestData.OtherCompanyId),
      TestData.Credentials(TestData.OtherEmail)
    ];

    List<string> messages = [];
    foreach (var credentials in rejected)
    {
      var response = await PostAsync("/login", credentials, CancellationToken.None).ConfigureAwait(false);
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
      messages.Add($"{response.Title}|{response.Detail}");
    }

    Assert.That(messages, Is.All.EqualTo("No autorizado|El correo, la contraseña o la empresa no son válidos."));
  }

  [TestCase("{}", "email password company_id")]
  [TestCase("""{"email":"sin-arroba","password":"x","company_id":0}""", "email company_id")]
  [Category("FR-006")]
  public async Task RejectsMissingOrInvalidValuesAsync(string json, string properties)
  {
    var response = await PostJsonAsync("/login", json, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EquivalentTo(properties.Split(' ')));
  }

  [Test]
  [Category("FR-011")]
  public async Task RecordsEveryAttemptAsync()
  {
    var userId = await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    await LoginFromAsync(TestData.Credentials(password: TestData.WrongPassword), "10.1.1.1").ConfigureAwait(false);
    await LoginFromAsync(TestData.Credentials(UnknownEmail), "10.1.1.2").ConfigureAwait(false);
    await LoginFromAsync(TestData.Credentials(), "10.1.1.3").ConfigureAwait(false);

    var attempts = await LoginAttemptsReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    var now = Clock.GetUtcNow().UtcDateTime;
    Assert.That(
      attempts.Select(attempt =>
        (attempt.UserId, attempt.Email, attempt.Success, attempt.AttemptedAt, attempt.IpAddress)),
      Is.EqualTo(
      [
        ((Guid?)userId, TestData.Email, false, now, "10.1.1.1"),
        ((Guid?)null, UnknownEmail, false, now, "10.1.1.2"),
        ((Guid?)userId, TestData.Email, true, now, "10.1.1.3")
      ]));
  }

  private async Task LoginFromAsync(object credentials, string forwardedFor) =>
    await PostAsync("/login", credentials, CancellationToken.None, forwardedFor: forwardedFor).ConfigureAwait(false);
}
