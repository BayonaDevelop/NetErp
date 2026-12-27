using System.Net;

namespace Company.Test.Integration;

[TestFixture(CompanyApiFactory.Wolverine)]
[TestFixture(CompanyApiFactory.MassTransit)]
[Category("FR-020")]
public sealed class HealthTests(string provider)
{
  [Test]
  public async Task IsHealthyWithTheDatabaseAsync()
  {
    var response = await GetHealthAsync(SqlServerFixture.ConnectionString).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(
      response.Body.GetRawText(),
      Is.EqualTo("""{"status":"Healthy","checks":[{"name":"self","status":"Healthy"},{"name":"database","status":"Healthy"}]}"""));
  }

  [Test]
  public async Task IsUnavailableWithoutTheDatabaseAndHidesInternalDataAsync()
  {
    var response = await GetHealthAsync(CompanyApiFactory.UnreachableConnectionString).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
    Assert.That(
      response.Body.GetRawText(),
      Is.EqualTo("""{"status":"Unhealthy","checks":[{"name":"self","status":"Healthy"},{"name":"database","status":"Unhealthy"}]}"""));
  }

  private async Task<ApiResponse> GetHealthAsync(string connectionString)
  {
    using var factory = new CompanyApiFactory(connectionString, provider, CompanyApiFactory.BusConnectionString);
    using var client = factory.CreateClient();
    return await ApiTestBase.SendAsync(client, HttpMethod.Get, "/health", null, CancellationToken.None)
      .ConfigureAwait(false);
  }
}
