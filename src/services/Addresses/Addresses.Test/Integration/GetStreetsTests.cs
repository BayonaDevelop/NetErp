using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU7")]
public sealed class GetStreetsTests : ChildCatalogTestBase
{
  private long _settlementId;

  protected override string Path => "/streets";

  protected override string ParentParameter => "settlement_id";

  [OneTimeSetUp]
  public async Task CreateStreetsAsync()
  {
    var hierarchy = await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    _settlementId = hierarchy.SettlementId;
    var other = new Settlement
    {
      LocalityId = hierarchy.LocalityId,
      SettlementTypeId = hierarchy.SettlementTypeId,
      Name = "Otra"
    };
    await TestData.SaveAsync([other], CancellationToken.None).ConfigureAwait(false);
    var streets = Enumerable.Range(1, TotalChildren - 1).Select(number => Create(_settlementId, $"Calle {number:00}"));
    await TestData.SaveAsync([.. streets, Create(other.Id, "Juárez")], CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  [Category("CA13")]
  public async Task ReturnsTheStreetsOfTheSettlementAsync() =>
    await AssertPagesOfTwelveAsync(_settlementId, TestData.StreetName, "id", "name").ConfigureAwait(false);

  [TestCase("Juár")]
  [TestCase("juar")]
  [Category("CA14")]
  public async Task FiltersByNameWithinTheSettlementAsync(string name)
  {
    var response = await GetChildrenAsync(_settlementId, CancellationToken.None, name).ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo([TestData.StreetName]));
  }

  private static Street Create(long settlementId, string name) => new() { SettlementId = settlementId, Name = name };
}
