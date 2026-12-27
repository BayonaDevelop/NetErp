using System.Net;

namespace Company.Test.Integration;

[TestFixture(CompanyApiFactory.Wolverine)]
[TestFixture(CompanyApiFactory.MassTransit)]
[Category("FR-019")]
public sealed class ServiceUnavailableTests(string provider)
{
  [TestCase(null, "Servicio no disponible")]
  [TestCase("en-US", "Service unavailable")]
  public async Task TheRegistrationIsUnavailableWithoutTheDatabaseAsync(string? language, string title)
  {
    using var factory = new CompanyApiFactory(
      CompanyApiFactory.UnreachableConnectionString, provider, CompanyApiFactory.BusConnectionString);
    using var client = factory.CreateClient();

    var response = await ApiTestBase.SendAsync(
        client, HttpMethod.Post, string.Empty, TestData.NewCompany(), CancellationToken.None, language)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable), response.Body.ToString());
    Assert.That(response.Title, Is.EqualTo(title));
  }
}
