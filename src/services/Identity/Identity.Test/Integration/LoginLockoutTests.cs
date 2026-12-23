using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU2")]
[Category("FR-010")]
public sealed class LoginLockoutTests : ApiTestBase
{
  private const string UnknownEmail = "nadie@empresa.mx";
  private const string FirstIp = "10.2.0.1";
  private const string SecondIp = "10.2.0.2";

  [SetUp]
  public async Task CreateAccountAsync() => await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

  [TestCase(FirstIp)]
  [TestCase(null)]
  [Category("CA05")]
  public async Task ThreeFailuresLockTheAccountEvenWithTheRightPasswordAsync(string? ipAddress)
  {
    await FailAsync(3, ipAddress).ConfigureAwait(false);

    var response = await LoginFromAsync(ipAddress).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    Assert.That(response.Body.TryGetProperty("access_token", out _), Is.False);
  }

  [Test]
  public async Task TwoFailuresDoNotLockTheAccountAsync()
  {
    await FailAsync(2, FirstIp).ConfigureAwait(false);

    var response = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task FailuresSpreadOverMoreThanTenMinutesDoNotLockAsync()
  {
    for (var failure = 0; failure < 3; failure++)
    {
      await FailAsync(1, FirstIp).ConfigureAwait(false);
      Clock.Advance(TimeSpan.FromMinutes(6));
    }

    var response = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task TheLockEndsTenMinutesAfterTheThirdFailureAsync()
  {
    await FailAsync(3, FirstIp).ConfigureAwait(false);

    Clock.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1));
    var before = await LoginFromAsync(FirstIp).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));
    var after = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    Assert.That(before.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    Assert.That(after.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task BlockedAttemptsAreNotSavedAndDoNotExtendTheLockAsync()
  {
    await FailAsync(3, FirstIp).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromMinutes(9));
    var blocked = await LoginFromAsync(FirstIp, TestData.WrongPassword).ConfigureAwait(false);
    var attempts = await LoginAttemptsReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromMinutes(1));

    var response = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    Assert.That(blocked.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    Assert.That(attempts, Has.Count.EqualTo(3));
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task ASuccessFromTheSameIpResetsTheCountAsync()
  {
    await FailAsync(2, FirstIp).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));
    await LoginFromAsync(FirstIp).ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));
    await FailAsync(2, FirstIp).ConfigureAwait(false);

    var response = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task ASuccessFromAnotherIpDoesNotResetTheCountAsync()
  {
    await FailAsync(2, FirstIp).ConfigureAwait(false);
    await LoginFromAsync(SecondIp).ConfigureAwait(false);
    await FailAsync(1, FirstIp).ConfigureAwait(false);

    var response = await LoginFromAsync(FirstIp).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
  }

  [Test]
  public async Task TheLockOnlyAppliesToItsIpAsync()
  {
    await FailAsync(3, FirstIp).ConfigureAwait(false);

    var response = await LoginFromAsync(SecondIp).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [Test]
  public async Task TheLockOnlyAppliesToItsAccountAsync()
  {
    await CreateUserAsync(CancellationToken.None, TestData.OtherEmail).ConfigureAwait(false);
    await FailAsync(3, FirstIp).ConfigureAwait(false);

    var response = await LoginFromAsync(FirstIp, email: TestData.OtherEmail).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [TestCase(TestData.CompanyId, FirstIp, HttpStatusCode.TooManyRequests)]
  [TestCase(TestData.OtherCompanyId, FirstIp, HttpStatusCode.TooManyRequests)]
  [TestCase(TestData.CompanyId, SecondIp, HttpStatusCode.Unauthorized)]
  public async Task AnUnknownEmailIsLockedInEveryCompanyFromItsIpAsync(
    long companyId, string ipAddress, HttpStatusCode expected)
  {
    await FailAsync(3, FirstIp, UnknownEmail).ConfigureAwait(false);

    var response = await PostAsync(
        "/login", TestData.Credentials(UnknownEmail, companyId: companyId), CancellationToken.None,
        forwardedFor: ipAddress)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(expected));
  }

  [Test]
  public async Task AnAddressSentByTheCallerDoesNotAvoidTheLockAsync()
  {
    await FailAsync(3, "1.2.3.4, 10.0.0.5").ConfigureAwait(false);

    var response = await LoginFromAsync("9.9.9.9, 10.0.0.5").ConfigureAwait(false);

    var attempts = await LoginAttemptsReader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    Assert.That(attempts.Select(attempt => attempt.IpAddress), Is.All.EqualTo("10.0.0.5"));
  }

  private async Task FailAsync(int times, string? ipAddress, string email = TestData.Email)
  {
    for (var failure = 0; failure < times; failure++)
    {
      var response = await LoginFromAsync(ipAddress, TestData.WrongPassword, email).ConfigureAwait(false);
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
  }

  private async Task<ApiResponse> LoginFromAsync(
    string? ipAddress, string password = TestData.Password, string email = TestData.Email) =>
    await PostAsync("/login", TestData.Credentials(email, password), CancellationToken.None, forwardedFor: ipAddress)
      .ConfigureAwait(false);
}
