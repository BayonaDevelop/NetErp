using System.Net;
using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class CreateAddressTests : CreateAddressTestBase
{
  [Test]
  public async Task UsesTheExistingStreetAsync()
  {
    var response = await PostAsync(AddressBody(StreetBody()), CancellationToken.None).ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
      Assert.That(response.Location, Is.EqualTo($"{BasePath}/{address.Id}"));
      Assert.That(address.StreetId, Is.EqualTo(Hierarchy.StreetId));
      Assert.That(address.ZipCode, Is.EqualTo(TestData.ZipCode));
      Assert.That(address.InternalNumber, Is.EqualTo("4B"));
      Assert.That(address.ExternalNumber, Is.EqualTo("123"));
      Assert.That(address.Indications, Is.EqualTo("Portón negro"));
    });
    await AssertCountsAsync(settlements: 1, streets: 1, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task CreatesTheMissingStreetInTheExistingSettlementAsync()
  {
    var response = await PostAsync(AddressBody(StreetBody("Libertad")), CancellationToken.None).ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That(address.Street.Name, Is.EqualTo("Libertad"));
    Assert.That(address.Street.SettlementId, Is.EqualTo(Hierarchy.SettlementId));
    await AssertCountsAsync(settlements: 1, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task CreatesAnotherSettlementWhenTheZipCodeDiffersAsync()
  {
    var response = await PostAsync(AddressBody(StreetBody(), "44170"), CancellationToken.None).ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That(address.Street.SettlementId, Is.Not.EqualTo(Hierarchy.SettlementId));
    Assert.That(address.Street.Settlement.ZipCode, Is.EqualTo("44170"));
    await AssertCountsAsync(settlements: 2, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task CreatesTheMissingSettlementWithoutCodeAsync()
  {
    var type = new SettlementType { Name = "Barrio" };
    await TestData.SaveAsync([type], CancellationToken.None).ConfigureAwait(false);

    var response = await PostAsync(AddressBody(StreetBody("Roble", "Nueva Esperanza", type.Id)), CancellationToken.None)
      .ConfigureAwait(false);

    var settlement = (await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false)).Street.Settlement;
    Assert.Multiple(() =>
    {
      Assert.That(settlement.Name, Is.EqualTo("Nueva Esperanza"));
      Assert.That(settlement.SettlementTypeId, Is.EqualTo(type.Id));
      Assert.That(settlement.LocalityId, Is.EqualTo(Hierarchy.LocalityId));
      Assert.That(settlement.ZipCode, Is.EqualTo(TestData.ZipCode));
      Assert.That(settlement.Code, Is.Null);
    });
  }

  [Test]
  public async Task ReferenceStreetsIgnoreTheZipCodeOfTheSettlementAsync()
  {
    var body = AddressBody(
      StreetBody("Roble", "Nueva Esperanza"), "99999", StreetBody(), StreetBody("Pino", "Sin Registro"));

    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.Multiple(() =>
    {
      Assert.That(address.StreetAId, Is.EqualTo(Hierarchy.StreetId));
      Assert.That(address.StreetB!.Name, Is.EqualTo("Pino"));
      Assert.That(address.StreetB.Settlement.Name, Is.EqualTo("Sin Registro"));
      Assert.That(address.StreetB.Settlement.ZipCode, Is.Null);
    });
    await AssertCountsAsync(settlements: 3, streets: 3, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task AcceptsStreetBWithoutStreetAAsync()
  {
    var response = await PostAsync(AddressBody(StreetBody(), streetB: StreetBody("Libertad")), CancellationToken.None)
      .ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That(address.StreetAId, Is.Null);
    Assert.That(address.StreetB!.Name, Is.EqualTo("Libertad"));
  }

  [Test]
  public async Task NewStreetRepeatedInTheRequestIsCreatedOnceAsync()
  {
    var body = AddressBody(
      StreetBody("Roble", "Nueva Esperanza"),
      streetA: StreetBody("ROBLE", "NUEVA ESPERANZA"),
      streetB: StreetBody("Roble", "Nueva Esperanza"));

    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That((long?[])[address.StreetAId, address.StreetBId], Is.All.EqualTo(address.StreetId));
    await AssertCountsAsync(settlements: 2, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [TestCase("AV. JUÁREZ", "americana")]
  [TestCase("  Av. Juárez  ", "  Americana ")]
  public async Task NamesIgnoreCaseAndOuterSpacesAsync(string street, string settlement)
  {
    var response = await PostAsync(AddressBody(StreetBody(street, settlement)), CancellationToken.None)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
    await AssertCountsAsync(settlements: 1, streets: 1, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task NamesWithDifferentAccentsAreDifferentAsync()
  {
    var response = await PostAsync(AddressBody(StreetBody("  Av. Juarez ")), CancellationToken.None)
      .ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That(address.Street.Name, Is.EqualTo("Av. Juarez"));
    await AssertCountsAsync(settlements: 1, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [TestCase(null)]
  [TestCase("  ")]
  public async Task WithoutZipCodeOnlyMatchesSettlementsWithoutZipCodeAsync(string? zipCode)
  {
    var withoutZipCode = CreateSettlement(null);
    await TestData.SaveAsync([withoutZipCode], CancellationToken.None).ConfigureAwait(false);

    var response = await PostAsync(AddressBody(StreetBody(), zipCode), CancellationToken.None).ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That(address.Street.SettlementId, Is.EqualTo(withoutZipCode.Id));
    Assert.That(address.ZipCode, Is.Null);
  }

  [Test]
  public async Task RepeatedSettlementsUseTheLowestIdentifierAsync()
  {
    await TestData.SaveAsync([CreateSettlement(TestData.ZipCode), CreateSettlement("44999")], CancellationToken.None)
      .ConfigureAwait(false);

    var response = await PostAsync(AddressBody(StreetBody(), streetA: StreetBody()), CancellationToken.None)
      .ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That(address.StreetId, Is.EqualTo(Hierarchy.StreetId));
    Assert.That(address.StreetAId, Is.EqualTo(Hierarchy.StreetId));
  }

  [Test]
  public async Task ReferencePrefersTheExistingSettlementOverTheOneCreatedByTheRequestAsync()
  {
    var response = await PostAsync(AddressBody(StreetBody(), "44170", StreetBody()), CancellationToken.None)
      .ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That(address.StreetId, Is.Not.EqualTo(Hierarchy.StreetId));
    Assert.That(address.StreetAId, Is.EqualTo(Hierarchy.StreetId));
  }

  [Test]
  public async Task ExistingSettlementKeepsItsTypeAsync()
  {
    var otherType = new SettlementType { Name = "Barrio" };
    await TestData.SaveAsync([otherType], CancellationToken.None).ConfigureAwait(false);

    var response = await PostAsync(AddressBody(StreetBody(settlementTypeId: otherType.Id)), CancellationToken.None)
      .ConfigureAwait(false);

    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That(address.Street.SettlementId, Is.EqualTo(Hierarchy.SettlementId));
    Assert.That(address.Street.Settlement.SettlementTypeId, Is.EqualTo(Hierarchy.SettlementTypeId));
  }

  private Settlement CreateSettlement(string? zipCode) => new()
  {
    Name = ExistingSettlement,
    LocalityId = Hierarchy.LocalityId,
    SettlementTypeId = Hierarchy.SettlementTypeId,
    ZipCode = zipCode
  };
}
