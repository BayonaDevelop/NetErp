using System.Net;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class CreateAddressValidationTests : CreateAddressTestBase
{
  private static readonly string[] StreetProperties = ["name", "settlement_name", "settlement_type_id", "locality_id"];

  [TearDown]
  public async Task NothingWasSavedAsync()
  {
    await AssertCountsAsync(settlements: 1, streets: 1, addresses: 0).ConfigureAwait(false);
  }

  [Test]
  public async Task MainStreetIsRequiredAsync()
  {
    var response = await PostAsync(AddressBody(null)).ConfigureAwait(false);

    AssertValidationErrors(response, "street");
  }

  [Test]
  public async Task EachMissingStreetValueIsReportedAsync()
  {
    var empty = new Dictionary<string, object?>();

    var response = await PostAsync(AddressBody(empty, streetA: empty, streetB: empty)).ConfigureAwait(false);

    var expected =
      from street in new[] { "street", "street_a", "street_b" }
      from property in StreetProperties
      select $"{street}.{property}";
    AssertValidationErrors(response, [.. expected]);
  }

  [Test]
  public async Task BlankNamesAreMissingValuesAsync()
  {
    var response = await PostAsync(AddressBody(StreetBody("   ", "  "))).ConfigureAwait(false);

    AssertValidationErrors(response, "street.name", "street.settlement_name");
  }

  [Test]
  public async Task UnknownLocalityAndSettlementTypeAreReportedAsync()
  {
    var street = StreetBody(settlementTypeId: 999_999);
    street["locality_id"] = 999_999;

    var response = await PostAsync(AddressBody(street)).ConfigureAwait(false);

    AssertValidationErrors(response, "street.settlement_type_id", "street.locality_id");
  }

  [Test]
  public async Task EveryInvalidValueIsReportedTogetherAsync()
  {
    var street = StreetBody(string.Empty);
    street["locality_id"] = 999_999;
    var body = AddressBody(street, new string('1', 16));
    body["internal_number"] = new string('2', 11);
    body["external_number"] = new string('3', 11);

    var response = await PostAsync(body).ConfigureAwait(false);

    AssertValidationErrors(
      response, "zip_code", "internal_number", "external_number", "street.name", "street.locality_id");
  }

  [TestCase("settlement_type_id")]
  [TestCase("locality_id")]
  public async Task NonNumericIdentifierIsAMalformedRequestAsync(string property)
  {
    var street = StreetBody();
    street[property] = "abc";

    var response = await PostAsync(AddressBody(street)).ConfigureAwait(false);

    AssertMalformed(response);
  }

  [TestCase("")]
  [TestCase("{\"street\":")]
  [TestCase("null")]
  public async Task MalformedBodyIsRejectedAsync(string body)
  {
    var response = await PostAsync(body).ConfigureAwait(false);

    AssertMalformed(response);
  }

  [Test]
  public async Task UnreachableDatabaseIsServiceUnavailableAsync()
  {
    var response = await SendWithoutDatabaseAsync(HttpMethod.Post, string.Empty, AddressBody(StreetBody()))
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
  }

  private static void AssertValidationErrors(ApiResponse response, params string[] expectedKeys)
  {
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
      Assert.That(response.ErrorKeys, Is.EquivalentTo(expectedKeys));
    });
  }

  private static void AssertMalformed(ApiResponse response)
  {
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
      Assert.That(response.Title, Is.EqualTo("Petición mal formada"));
      Assert.That(response.ErrorKeys, Is.Empty);
    });
  }
}
