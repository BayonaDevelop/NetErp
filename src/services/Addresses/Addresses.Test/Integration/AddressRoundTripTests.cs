using System.Net;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("SC-005")]
public sealed class AddressRoundTripTests : CreateAddressTestBase
{
  private static readonly string[] SentProperties = ["zip_code", "internal_number", "external_number", "indications"];

  [Test]
  public async Task AnAddressWithEveryValueIsReturnedAsItWasSentAsync()
  {
    var body = AddressBody(StreetBody(), streetA: StreetBody("Libertad"), streetB: StreetBody("Pino", "Sin Registro"));

    var address = await SaveAndGetAsync(body).ConfigureAwait(false);

    AssertCommonValues(address, body);
    Assert.Multiple(() =>
    {
      Assert.That(address.Number("settlement_id"), Is.EqualTo(Hierarchy.SettlementId));
      Assert.That(address.Number("street_id"), Is.EqualTo(Hierarchy.StreetId));
      Assert.That(address.Text("settlement_name"), Is.EqualTo(ExistingSettlement));
      Assert.That(address.Text("street_name"), Is.EqualTo(ExistingStreet));
      Assert.That(address.Text("street_a_name"), Is.EqualTo("Libertad"));
      Assert.That(address.Text("street_b_name"), Is.EqualTo("Pino"));
    });
  }

  [Test]
  public async Task AnAddressWithoutOptionalValuesIsReturnedAsItWasSentAsync()
  {
    var body = AddressBody(StreetBody("Roble", "Nueva Esperanza"));
    foreach (var property in SentProperties)
    {
      body[property] = null;
    }

    var address = await SaveAndGetAsync(body).ConfigureAwait(false);

    AssertCommonValues(address, body);
    Assert.Multiple(() =>
    {
      Assert.That(address.Text("settlement_name"), Is.EqualTo("Nueva Esperanza"));
      Assert.That(address.Text("street_name"), Is.EqualTo("Roble"));
      Assert.That(address.Number("street_a_id"), Is.Null);
      Assert.That(address.Number("street_b_id"), Is.Null);
    });
  }

  private async Task<ApiResponse> SaveAndGetAsync(Dictionary<string, object?> body)
  {
    var created = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);
    Assert.That(created.Status, Is.EqualTo(HttpStatusCode.Created));
    var loaded = await GetAsync($"/{created.Number("id")}", CancellationToken.None).ConfigureAwait(false);
    Assert.That(loaded.Status, Is.EqualTo(HttpStatusCode.OK));
    return loaded;
  }

  private void AssertCommonValues(ApiResponse address, Dictionary<string, object?> body)
  {
    Assert.Multiple(() =>
    {
      Assert.That(SentProperties.Select(address.Text), Is.EqualTo(SentProperties.Select(property => body[property])));
      Assert.That(address.Number("country_id"), Is.EqualTo(TestData.CountryId));
      Assert.That(address.Number("state_id"), Is.EqualTo(TestData.StateId));
      Assert.That(address.Number("municipality_id"), Is.EqualTo(Hierarchy.MunicipalityId));
      Assert.That(address.Number("locality_id"), Is.EqualTo(Hierarchy.LocalityId));
      Assert.That(address.Number("settlement_type_id"), Is.EqualTo(Hierarchy.SettlementTypeId));
      Assert.That(address.Text("settlement_type_name"), Is.EqualTo(TestData.SettlementTypeName));
    });
  }
}
