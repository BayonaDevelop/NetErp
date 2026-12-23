using System.Net;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("FR-025")]
public sealed class ServiceUnavailableTests : ApiTestBase
{
  private const string AddressJson =
    """{"street":{"name":"Roble","settlement_name":"Americana","settlement_type_id":1,"locality_id":1}}""";

  private AddressesApiFactory _factory = null!;
  private HttpClient _client = null!;

  [OneTimeSetUp]
  public void StartApiWithoutDatabase()
  {
    _factory = new AddressesApiFactory(AddressesApiFactory.UnreachableConnectionString);
    _client = _factory.CreateClient();
  }

  [OneTimeTearDown]
  public void StopApiWithoutDatabase()
  {
    _client.Dispose();
    _factory.Dispose();
  }

  [TestCase("GET", "/countries", null)]
  [TestCase("GET", "/states?country_id=1", null)]
  [TestCase("GET", "/municipalities?state_id=1", null)]
  [TestCase("GET", "/localities?municipality_id=1", null)]
  [TestCase("GET", "/settlement-types", null)]
  [TestCase("GET", "/settlements?locality_id=1", null)]
  [TestCase("GET", "/streets?settlement_id=1", null)]
  [TestCase("GET", "/1", null)]
  [TestCase("POST", "", AddressJson)]
  public async Task EveryOperationIsUnavailableWithoutTheDatabaseAsync(string method, string path, string? json)
  {
    var spanish = await SendAsync(null).ConfigureAwait(false);
    var english = await SendAsync("en-US").ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(spanish.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
      Assert.That(spanish.Title, Is.EqualTo("Servicio no disponible"));
      Assert.That(english.Title, Is.EqualTo("Service unavailable"));
    });

    async Task<ApiResponse> SendAsync(string? language) =>
      await ApiTestBase.SendAsync(
          _client, HttpMethod.Parse(method), path, json, null, language, CancellationToken.None)
        .ConfigureAwait(false);
  }
}
