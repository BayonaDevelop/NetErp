using System.Net;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU8")]
[Category("SC-004")]
public sealed class CreateAddressValidationTests : CreateAddressTestBase
{
  private const int UnknownId = 999_999;

  private static readonly string[] Streets = ["street", "street_a", "street_b"];

  private static readonly string[] StreetProperties = ["name", "settlement_name", "settlement_type_id", "locality_id"];

  [TearDown]
  public async Task NothingWasSavedAsync() =>
    await AssertCountsAsync(settlements: 1, streets: 1, addresses: 0, CancellationToken.None).ConfigureAwait(false);

  [Test]
  [Category("FR-010")]
  public async Task TheMainStreetIsRequiredAsync() =>
    await AssertInvalidAsync(AddressBody(null), "street").ConfigureAwait(false);

  [Test]
  [Category("FR-010")]
  public async Task ReportsEveryMissingValueOfEachStreetAsync()
  {
    var empty = new Dictionary<string, object?>();

    await AssertInvalidAsync(
        AddressBody(empty, streetA: empty, streetB: empty),
        [.. from street in Streets from property in StreetProperties select $"{street}.{property}"])
      .ConfigureAwait(false);
  }

  [Test]
  [Category("FR-010")]
  public async Task BlankNamesAreMissingValuesAsync() =>
    await AssertInvalidAsync(AddressBody(StreetBody("   ", "  ")), "street.name", "street.settlement_name")
      .ConfigureAwait(false);

  [Test]
  [Category("FR-011")]
  public async Task ReportsAnUnknownLocalityAndSettlementTypeOfEachStreetAsync()
  {
    var unknown = StreetBody(settlementTypeId: UnknownId);
    unknown["locality_id"] = UnknownId;

    await AssertInvalidAsync(
        AddressBody(unknown, streetA: unknown, streetB: unknown),
        [.. Streets.Select(street => $"{street}.settlement_type_id"), .. Streets.Select(street => $"{street}.locality_id")])
      .ConfigureAwait(false);
  }

  [Test]
  [Category("FR-009")]
  [Category("FR-012")]
  public async Task ReportsEveryInvalidValueTogetherAsync()
  {
    var street = StreetBody(string.Empty);
    street["locality_id"] = UnknownId;
    var body = AddressBody(street, new string('1', 16));
    body["internal_number"] = new string('2', 11);
    body["external_number"] = new string('3', 11);

    await AssertInvalidAsync(
        body, "zip_code", "internal_number", "external_number", "street.name", "street.locality_id")
      .ConfigureAwait(false);
  }

  [Test]
  public async Task ANonNumericIdentifierIsAMalformedRequestAsync()
  {
    var street = StreetBody();
    street["settlement_type_id"] = "abc";

    AssertMalformed(await PostAsync(AddressBody(street), CancellationToken.None).ConfigureAwait(false));
  }

  [TestCase("")]
  [TestCase("null")]
  [TestCase("""{"street":""")]
  public async Task ABodyThatIsNotWellFormedIsAMalformedRequestAsync(string json) =>
    AssertMalformed(await PostAsync(json, CancellationToken.None).ConfigureAwait(false));

  private async Task AssertInvalidAsync(Dictionary<string, object?> body, params string[] properties)
  {
    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.EquivalentTo(properties));
  }

  private static void AssertMalformed(ApiResponse response)
  {
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.Title, Is.EqualTo("Petición mal formada"));
    Assert.That(response.ErrorKeys, Is.Empty);
  }
}
