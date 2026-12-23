using System.Net;
using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU8")]
public sealed class CreateAddressTests : CreateAddressTestBase
{
  private const string NewStreet = "Roble";
  private const string NewSettlement = "Nueva Esperanza";
  private const string OtherZipCode = "44170";

  [Test]
  [Category("CA15")]
  [Category("FR-018")]
  public async Task UsesTheExistingStreetAsync()
  {
    var (response, address) = await CreateAsync(AddressBody(StreetBody())).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Location, Is.EqualTo($"{BasePath}/{address.Id}"));
      Assert.That(address.StreetId, Is.EqualTo(Hierarchy.StreetId));
      Assert.That(address.StreetAId, Is.Null);
      Assert.That(address.StreetBId, Is.Null);
      Assert.That(address.ZipCode, Is.EqualTo(TestData.ZipCode));
      Assert.That(address.InternalNumber, Is.EqualTo("4B"));
      Assert.That(address.ExternalNumber, Is.EqualTo("123"));
      Assert.That(address.Indications, Is.EqualTo("Portón negro"));
    });
    await AssertCountsAsync(settlements: 1, streets: 1, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  [Category("FR-015")]
  public async Task CreatesTheMissingStreetInTheExistingSettlementAsync()
  {
    var (_, address) = await CreateAsync(AddressBody(StreetBody(NewStreet))).ConfigureAwait(false);

    Assert.That(address.Street.Name, Is.EqualTo(NewStreet));
    Assert.That(address.Street.SettlementId, Is.EqualTo(Hierarchy.SettlementId));
    await AssertCountsAsync(settlements: 1, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  [Category("FR-015")]
  public async Task DoesNotReuseAStreetOfAnotherSettlementAsync()
  {
    var (_, address) = await CreateAsync(AddressBody(StreetBody(settlementName: NewSettlement))).ConfigureAwait(false);

    Assert.That(address.StreetId, Is.Not.EqualTo(Hierarchy.StreetId));
    Assert.That(address.Street.Name, Is.EqualTo(ExistingStreet));
    await AssertCountsAsync(settlements: 2, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  [Category("FR-014")]
  public async Task CreatesAnotherSettlementWhenTheZipCodeDiffersAsync()
  {
    var (_, address) = await CreateAsync(AddressBody(StreetBody(), OtherZipCode)).ConfigureAwait(false);

    Assert.That(address.Street.SettlementId, Is.Not.EqualTo(Hierarchy.SettlementId));
    Assert.That(address.Street.Settlement.ZipCode, Is.EqualTo(OtherZipCode));
    await AssertCountsAsync(settlements: 2, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  [Category("FR-014")]
  public async Task CreatesTheMissingSettlementWithTheSentTypeAndWithoutCodeAsync()
  {
    var type = await SaveSettlementTypeAsync().ConfigureAwait(false);

    var (_, address) = await CreateAsync(AddressBody(StreetBody(NewStreet, NewSettlement, type.Id)))
      .ConfigureAwait(false);

    var settlement = address.Street.Settlement;
    Assert.Multiple(() =>
    {
      Assert.That(settlement.Name, Is.EqualTo(NewSettlement));
      Assert.That(settlement.SettlementTypeId, Is.EqualTo(type.Id));
      Assert.That(settlement.LocalityId, Is.EqualTo(Hierarchy.LocalityId));
      Assert.That(settlement.ZipCode, Is.EqualTo(TestData.ZipCode));
      Assert.That(settlement.Code, Is.Null);
    });
  }

  [Test]
  public async Task AnExistingSettlementKeepsItsTypeAsync()
  {
    var type = await SaveSettlementTypeAsync().ConfigureAwait(false);

    var (_, address) = await CreateAsync(AddressBody(StreetBody(settlementTypeId: type.Id))).ConfigureAwait(false);

    Assert.That(address.Street.SettlementId, Is.EqualTo(Hierarchy.SettlementId));
    Assert.That(address.Street.Settlement.SettlementTypeId, Is.EqualTo(Hierarchy.SettlementTypeId));
  }

  [Test]
  [Category("FR-014")]
  public async Task ReferenceStreetsIgnoreTheZipCodeAsync()
  {
    var body = AddressBody(
      StreetBody(NewStreet, NewSettlement), OtherZipCode, StreetBody(), StreetBody("Pino", "Sin Registro"));

    var (_, address) = await CreateAsync(body).ConfigureAwait(false);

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
  [Category("FR-014")]
  public async Task AReferencePrefersTheSettlementWithTheLowestIdentifierAsync()
  {
    var (_, address) = await CreateAsync(AddressBody(StreetBody(), OtherZipCode, StreetBody())).ConfigureAwait(false);

    Assert.That(address.StreetId, Is.Not.EqualTo(Hierarchy.StreetId));
    Assert.That(address.StreetAId, Is.EqualTo(Hierarchy.StreetId));
  }

  [Test]
  [Category("FR-014")]
  public async Task RepeatedSettlementsUseTheLowestIdentifierAsync()
  {
    await TestData.SaveAsync(
        [CreateSettlement(TestData.ZipCode), CreateSettlement(OtherZipCode)], CancellationToken.None)
      .ConfigureAwait(false);

    var (_, address) = await CreateAsync(AddressBody(StreetBody(), streetA: StreetBody())).ConfigureAwait(false);

    Assert.That((long?[])[address.StreetId, address.StreetAId], Is.All.EqualTo(Hierarchy.StreetId));
  }

  [Test]
  [Category("FR-010")]
  public async Task AcceptsStreetBWithoutStreetAAsync()
  {
    var (_, address) = await CreateAsync(AddressBody(StreetBody(), streetB: StreetBody(NewStreet)))
      .ConfigureAwait(false);

    Assert.That(address.StreetAId, Is.Null);
    Assert.That(address.StreetB!.Name, Is.EqualTo(NewStreet));
  }

  [Test]
  public async Task CreatesOnceANewStreetRepeatedInTheRequestAsync()
  {
    var body = AddressBody(
      StreetBody(NewStreet, NewSettlement),
      streetA: StreetBody(NewStreet.ToUpperInvariant(), NewSettlement.ToUpperInvariant()),
      streetB: StreetBody(NewStreet, NewSettlement));

    var (_, address) = await CreateAsync(body).ConfigureAwait(false);

    Assert.That((long?[])[address.StreetAId, address.StreetBId], Is.All.EqualTo(address.StreetId));
    await AssertCountsAsync(settlements: 2, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [TestCase("AV. JUÁREZ", "americana")]
  [TestCase("  Av. Juárez  ", "  Americana ")]
  [Category("FR-013")]
  public async Task NamesIgnoreCaseAndOuterSpacesAsync(string street, string settlement)
  {
    var (_, address) = await CreateAsync(AddressBody(StreetBody(street, settlement))).ConfigureAwait(false);

    Assert.That(address.StreetId, Is.EqualTo(Hierarchy.StreetId));
    await AssertCountsAsync(settlements: 1, streets: 1, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  [Category("FR-013")]
  public async Task NamesWithDifferentAccentsAreDifferentAsync()
  {
    var (_, address) = await CreateAsync(AddressBody(StreetBody("  Av. Juarez "))).ConfigureAwait(false);

    Assert.That(address.Street.Name, Is.EqualTo("Av. Juarez"));
    await AssertCountsAsync(settlements: 1, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [TestCase(null)]
  [TestCase("  ")]
  [Category("FR-014")]
  public async Task WithoutZipCodeOnlyMatchesASettlementWithoutZipCodeAsync(string? zipCode)
  {
    var settlement = CreateSettlement(null);
    await TestData.SaveAsync([settlement], CancellationToken.None).ConfigureAwait(false);

    var (_, address) = await CreateAsync(AddressBody(StreetBody(), zipCode)).ConfigureAwait(false);

    Assert.That(address.Street.SettlementId, Is.EqualTo(settlement.Id));
    Assert.That(address.ZipCode, Is.Null);
  }

  private async Task<(ApiResponse Response, Address Address)> CreateAsync(Dictionary<string, object?> body)
  {
    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
    return (response, await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false));
  }

  private static async Task<SettlementType> SaveSettlementTypeAsync()
  {
    var type = new SettlementType { Name = "Barrio" };
    await TestData.SaveAsync([type], CancellationToken.None).ConfigureAwait(false);
    return type;
  }

  private Settlement CreateSettlement(string? zipCode) => new()
  {
    Name = ExistingSettlement,
    LocalityId = Hierarchy.LocalityId,
    SettlementTypeId = Hierarchy.SettlementTypeId,
    ZipCode = zipCode
  };
}
