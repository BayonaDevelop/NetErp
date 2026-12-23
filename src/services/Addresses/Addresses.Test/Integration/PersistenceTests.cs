using Addresses.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class PersistenceTests
{
  private Hierarchy _hierarchy = null!;

  [SetUp]
  public async Task CreateHierarchyAsync() =>
    _hierarchy = await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);

  [Test]
  public async Task AnAddressNavigatesToItsWholeHierarchyAsync()
  {
    var address = new Address { StreetId = _hierarchy.StreetId, StreetAId = _hierarchy.StreetId };
    await TestData.SaveAsync([address], CancellationToken.None).ConfigureAwait(false);

    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      var loaded = await context.Addresses
        .Include(item => item.StreetA)
        .Include(item => item.StreetB)
        .Include(item => item.Street.Settlement.SettlementType)
        .Include(item => item.Street.Settlement.Locality.Municipality.City.Country)
        .SingleAsync(item => item.Id == address.Id, CancellationToken.None)
        .ConfigureAwait(false);

      var settlement = loaded.Street.Settlement;
      Assert.Multiple(() =>
      {
        Assert.That(loaded.StreetA!.Id, Is.EqualTo(_hierarchy.StreetId));
        Assert.That(loaded.StreetB, Is.Null);
        Assert.That(settlement.SettlementType.Name, Is.EqualTo(TestData.SettlementTypeName));
        Assert.That(settlement.Locality.Municipality.City.Id, Is.EqualTo(TestData.StateId));
        Assert.That(settlement.Locality.Municipality.City.Country.Name, Is.EqualTo("México"));
      });
    }
  }

  [Test]
  public async Task CountriesAndStatesKeepTheirOwnIdentifierAsync()
  {
    var country = TestData.CreateCountry(900, "Perú");
    var state = TestData.CreateState(901, country.Id, "Lima");
    var type = new SettlementType { Name = "Barrio" };

    await TestData.SaveAsync([country, state, type], CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(country.Id, Is.EqualTo(900));
      Assert.That(state.Id, Is.EqualTo(901));
      Assert.That(type.Id, Is.GreaterThan(_hierarchy.SettlementTypeId));
    });
  }

  [Test]
  public async Task CoordinatesKeepEightDecimalsAsync()
  {
    var locality = new Locality
    {
      MunicipalityId = _hierarchy.MunicipalityId,
      Code = 2,
      Name = "Centro",
      Latitude = 20.67359812m,
      Longitude = -103.34380312m
    };
    await TestData.SaveAsync([locality], CancellationToken.None).ConfigureAwait(false);

    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      var loaded = await context.Localities.SingleAsync(item => item.Id == locality.Id, CancellationToken.None)
        .ConfigureAwait(false);

      Assert.That((loaded.Latitude, loaded.Longitude), Is.EqualTo((locality.Latitude, locality.Longitude)));
    }
  }
}
