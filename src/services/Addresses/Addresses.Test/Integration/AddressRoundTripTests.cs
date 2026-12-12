using System.Net;
using System.Text.Json;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class AddressRoundTripTests : CreateAddressTestBase
{
  private static readonly string[] ScalarProperties =
    ["zip_code", "internal_number", "external_number", "indications"];

  [Test]
  public async Task AddressOnAnExistingStreetKeepsEveryValueAsync()
  {
    var body = AddressBody(StreetBody(), streetA: StreetBody(), streetB: StreetBody());

    var address = await SaveAndGetAsync(body, CancellationToken.None).ConfigureAwait(false);

    AssertScalars(address, body);
    AssertHierarchy(address);
    AssertNames(address, ExistingStreet, ExistingStreet, ExistingStreet, ExistingSettlement);
    Assert.Multiple(() =>
    {
      Assert.That(GetIdentifier(address, "settlement_id"), Is.EqualTo(Hierarchy.SettlementId));
      Assert.That(GetIdentifier(address, "street_id"), Is.EqualTo(Hierarchy.StreetId));
      Assert.That(GetIdentifier(address, "street_a_id"), Is.EqualTo(Hierarchy.StreetId));
      Assert.That(GetIdentifier(address, "street_b_id"), Is.EqualTo(Hierarchy.StreetId));
    });
  }

  [Test]
  public async Task AddressOnNewStreetsWithoutOptionalValuesKeepsEveryValueAsync()
  {
    var body = AddressBody(StreetBody("Roble", "Nueva Esperanza"), zipCode: null);
    body["internal_number"] = null;
    body["external_number"] = null;
    body["indications"] = null;

    var address = await SaveAndGetAsync(body, CancellationToken.None).ConfigureAwait(false);

    AssertScalars(address, body);
    AssertHierarchy(address);
    AssertNames(address, "Roble", null, null, "Nueva Esperanza");
    Assert.Multiple(() =>
    {
      Assert.That(GetIdentifier(address, "settlement_id"), Is.Not.EqualTo(Hierarchy.SettlementId));
      Assert.That(address.GetProperty("street_a_id").ValueKind, Is.EqualTo(JsonValueKind.Null));
      Assert.That(address.GetProperty("street_b_id").ValueKind, Is.EqualTo(JsonValueKind.Null));
    });
  }

  private async Task<JsonElement> SaveAndGetAsync(Dictionary<string, object?> body, CancellationToken cancellationToken)
  {
    var created = await PostAsync(body, cancellationToken).ConfigureAwait(false);
    var loaded = await GetAsync($"/{GetIdentifier(created.Body, "id")}", cancellationToken).ConfigureAwait(false);

    Assert.That(created.Status, Is.EqualTo(HttpStatusCode.Created));
    Assert.That(loaded.Status, Is.EqualTo(HttpStatusCode.OK));
    return loaded.Body;
  }

  private static void AssertScalars(JsonElement address, Dictionary<string, object?> body)
  {
    Assert.Multiple(() =>
    {
      foreach (var property in ScalarProperties)
      {
        Assert.That(address.GetProperty(property).GetString(), Is.EqualTo(body[property]), property);
      }
    });
  }

  private void AssertHierarchy(JsonElement address)
  {
    Assert.Multiple(() =>
    {
      Assert.That(GetIdentifier(address, "country_id"), Is.EqualTo(TestData.CountryId));
      Assert.That(GetIdentifier(address, "state_id"), Is.EqualTo(TestData.StateId));
      Assert.That(GetIdentifier(address, "municipality_id"), Is.EqualTo(Hierarchy.MunicipalityId));
      Assert.That(GetIdentifier(address, "locality_id"), Is.EqualTo(Hierarchy.LocalityId));
      Assert.That(GetIdentifier(address, "settlement_type_id"), Is.EqualTo(Hierarchy.SettlementTypeId));
    });
  }

  private static void AssertNames(
    JsonElement address, string street, string? streetA, string? streetB, string settlement)
  {
    Assert.Multiple(() =>
    {
      Assert.That(address.GetProperty("street_name").GetString(), Is.EqualTo(street));
      Assert.That(address.GetProperty("street_a_name").GetString(), Is.EqualTo(streetA));
      Assert.That(address.GetProperty("street_b_name").GetString(), Is.EqualTo(streetB));
      Assert.That(address.GetProperty("settlement_name").GetString(), Is.EqualTo(settlement));
      Assert.That(
        address.GetProperty("settlement_type_name").GetString(), Is.EqualTo(TestData.SettlementTypeName));
    });
  }

  private static long GetIdentifier(JsonElement element, string property) => element.GetProperty(property).GetInt64();
}
