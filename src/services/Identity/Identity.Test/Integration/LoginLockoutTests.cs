using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class LoginLockoutTests : ApiTestBase
{
  private const string FirstIp = "10.2.0.1";
  private const string SecondIp = "10.2.0.2";

  [Test]
  public async Task ThreeFailuresLockTheAccountAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    await FailAsync(3, FirstIp).ConfigureAwait(false);

    var response = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    var attempts = await LoginAttemptsReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    Assert.That(attempts, Has.Count.EqualTo(3));
  }

  [Test]
  public async Task LockLastsTenMinutesFromTheThirdFailureAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    await FailAsync(3, FirstIp).ConfigureAwait(false);

    Clock.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1));
    var stillLocked = await LoginFromAsync(FirstIp).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));
    var unlocked = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    Assert.That(stillLocked.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    Assert.That(unlocked.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task SuccessFromTheSameIpResetsTheCountAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    await FailAsync(2, FirstIp).ConfigureAwait(false);
    await LoginFromAsync(FirstIp).ConfigureAwait(false);
    await FailAsync(2, FirstIp).ConfigureAwait(false);

    var response = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task SuccessFromAnotherIpDoesNotResetTheCountAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    await FailAsync(2, FirstIp).ConfigureAwait(false);
    await LoginFromAsync(SecondIp).ConfigureAwait(false);
    await FailAsync(1, FirstIp).ConfigureAwait(false);

    var response = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
  }

  [Test]
  public async Task UnknownAccountIsAlsoLockedAsync()
  {
    var credentials = TestData.Credentials("nadie@empresa.mx");
    for (var attempt = 0; attempt < 3; attempt++)
    {
      await PostAsync("/login", credentials, CancellationToken.None, forwardedFor: FirstIp).ConfigureAwait(false);
    }

    var response = await PostAsync("/login", credentials, CancellationToken.None, forwardedFor: FirstIp)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
  }

  [Test]
  public async Task LockedAccountCanLogInFromAnotherIpAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    await FailAsync(3, FirstIp).ConfigureAwait(false);

    var response = await LoginFromAsync(SecondIp).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task OnlyTheLastForwardedAddressCountsAsync()
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    await FailAsync(3, "1.2.3.4, 10.0.0.5").ConfigureAwait(false);

    var response = await LoginFromAsync("9.9.9.9, 10.0.0.5").ConfigureAwait(false);

    var attempts = await LoginAttemptsReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    Assert.That(attempts.Select(attempt => attempt.IpAddress), Is.All.EqualTo("10.0.0.5"));
  }

  [TestCase(null, "Demasiados intentos", "bloqueada")]
  [TestCase("en-US", "Too many attempts", "locked")]
  public async Task LockMessageUsesTheRequestedLanguageAsync(string? language, string title, string detail)
  {
    await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);
    await FailAsync(3, FirstIp).ConfigureAwait(false);

    var response = await PostAsync(
        "/login", TestData.Credentials(), CancellationToken.None, language: language, forwardedFor: FirstIp)
      .ConfigureAwait(false);

    Assert.That(response.Title, Is.EqualTo(title));
    Assert.That(response.Detail, Does.Contain(detail));
  }

  private async Task FailAsync(int times, string forwardedFor)
  {
    for (var attempt = 0; attempt < times; attempt++)
    {
      var response = await PostAsync(
          "/login", TestData.Credentials(password: "Equivocada1"), CancellationToken.None,
          forwardedFor: forwardedFor)
        .ConfigureAwait(false);
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
  }

  private async Task<ApiResponse> LoginFromAsync(string forwardedFor) =>
    await PostAsync("/login", TestData.Credentials(), CancellationToken.None, forwardedFor: forwardedFor)
      .ConfigureAwait(false);
}
