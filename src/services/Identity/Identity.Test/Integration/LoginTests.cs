using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class LoginTests : ApiTestBase
{
  [Test]
  public async Task LoginReturnsSignedTokensAsync()
  {
    var userId = await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await PostAsync("/login", TestData.Credentials(), CancellationToken.None).ConfigureAwait(false);

    var accessToken = response.Text("access_token");
    var token = TokenReader.Read(accessToken);
    var payload = TokenReader.PayloadJson(accessToken);
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Text("token_type"), Is.EqualTo("Bearer"));
      Assert.That(response.Body.GetProperty("expires_in").GetInt32(), Is.EqualTo(600));
      Assert.That(response.Text("refresh_token"), Is.Not.Empty);
      Assert.That(token.Alg, Is.EqualTo("HS256"));
      Assert.That(token.Issuer, Is.EqualTo("neterp-identity"));
      Assert.That(token.Audiences, Is.EqualTo(["neterp"]));
      Assert.That(token.Subject, Is.EqualTo($"{userId}"));
      Assert.That(payload.GetProperty("company_id").GetInt64(), Is.EqualTo(TestData.CompanyId));
      Assert.That(payload.GetProperty("role").GetString(), Is.EqualTo(TestData.SellerRoleName));
      Assert.That(token.Id, Is.Not.Empty);
      Assert.That(payload.GetProperty("exp").GetInt64() - payload.GetProperty("iat").GetInt64(), Is.EqualTo(600));
      Assert.That(TokenReader.Payload(accessToken), Does.Not.Contain(TestData.Email));
    });
  }

  [Test]
  public async Task TokenLifetimeComesFromTokenTimeOutAsync()
  {
    using var factory = new IdentityApiFactory(1);
    using var client = factory.CreateClient();
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await SendAsync(
        client, HttpMethod.Post, "/login", System.Text.Json.JsonSerializer.Serialize(TestData.Credentials()),
        CancellationToken.None)
      .ConfigureAwait(false);

    var payload = TokenReader.PayloadJson(response.Text("access_token"));
    Assert.Multiple(() =>
    {
      Assert.That(response.Body.GetProperty("expires_in").GetInt32(), Is.EqualTo(60));
      Assert.That(payload.GetProperty("exp").GetInt64() - payload.GetProperty("iat").GetInt64(), Is.EqualTo(60));
    });
  }

  [Test]
  public async Task FailedLoginsLookTheSameAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    await PostAsync(
        "/users", TestData.NewUser("inactivo@empresa.mx"), CancellationToken.None)
      .ConfigureAwait(false);
    await SqlServerFixture.ExecuteAsync(
        "UPDATE [sec].[Users] SET [IsActive] = 0 WHERE [Email] = N'inactivo@empresa.mx'", CancellationToken.None)
      .ConfigureAwait(false);

    var wrongPassword = await PostAsync(
        "/login", TestData.Credentials(password: "Equivocada1"), CancellationToken.None, forwardedFor: "10.0.0.1")
      .ConfigureAwait(false);
    var unknownEmail = await PostAsync(
        "/login", TestData.Credentials("nadie@empresa.mx"), CancellationToken.None, forwardedFor: "10.0.0.2")
      .ConfigureAwait(false);
    var inactiveUser = await PostAsync(
        "/login", TestData.Credentials("inactivo@empresa.mx"), CancellationToken.None, forwardedFor: "10.0.0.3")
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      foreach (var response in (ApiResponse[])[wrongPassword, unknownEmail, inactiveUser])
      {
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(response.Detail, Is.EqualTo(wrongPassword.Detail));
        Assert.That(response.Title, Is.EqualTo("No autorizado"));
      }
    });
  }

  [Test]
  public async Task InvalidEmailFormatIsAValidationErrorAsync()
  {
    var response = await PostAsync("/login", TestData.Credentials("sin-arroba"), CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EqualTo(["email"]));
  }

  [Test]
  public async Task EveryAttemptIsRecordedAsync()
  {
    var userId = await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    await PostAsync("/login", TestData.Credentials(password: "Equivocada1"), CancellationToken.None, forwardedFor: "10.1.1.1")
      .ConfigureAwait(false);
    await PostAsync("/login", TestData.Credentials("nadie@empresa.mx"), CancellationToken.None, forwardedFor: "10.1.1.2")
      .ConfigureAwait(false);
    await PostAsync("/login", TestData.Credentials(), CancellationToken.None, forwardedFor: "10.1.1.3")
      .ConfigureAwait(false);

    var attempts = await LoginAttemptsReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    var now = Clock.GetUtcNow().UtcDateTime;
    Assert.That(
      attempts.Select(attempt => (attempt.UserId, attempt.Email, attempt.Success, attempt.AttemptedAt, attempt.IpAddress)),
      Is.EqualTo(
      [
        ((Guid?)userId, TestData.Email, false, now, "10.1.1.1"),
        ((Guid?)null, "nadie@empresa.mx", false, now, "10.1.1.2"),
        ((Guid?)userId, TestData.Email, true, now, "10.1.1.3")
      ]));
  }
}
