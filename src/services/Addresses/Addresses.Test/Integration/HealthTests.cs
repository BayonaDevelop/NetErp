using System.Net;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("Health")]
public sealed class HealthTests : ApiTestBase
{
  [Test]
  public async Task IsHealthyWithTheDatabaseAsync()
  {
    var response = await GetAsync("/health", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(
      response.Body.GetRawText(),
      Is.EqualTo("""{"status":"Healthy","checks":[{"name":"self","status":"Healthy"},{"name":"database","status":"Healthy"}]}"""));
  }

  [Test]
  public async Task IsUnavailableWithoutTheDatabaseAndHidesInternalDataAsync()
  {
    var response = await SendWithoutDatabaseAsync(HttpMethod.Get, "/health", CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
    Assert.That(
      response.Body.GetRawText(),
      Is.EqualTo("""{"status":"Unhealthy","checks":[{"name":"self","status":"Healthy"},{"name":"database","status":"Unhealthy"}]}"""));
  }
}
