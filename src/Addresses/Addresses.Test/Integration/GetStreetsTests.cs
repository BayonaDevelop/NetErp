using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class GetStreetsTests : ChildCatalogTestBase
{
  private Hierarchy _hierarchy = null!;

  protected override string Path => "/streets";

  protected override string ParentParameter => "settlement_id";

  [OneTimeSetUp]
  public async Task CreateStreetsAsync()
  {
    _hierarchy = await TestData.CreateHierarchyAsync().ConfigureAwait(false);
    var other = new Settlement
    {
      LocalityId = _hierarchy.LocalityId,
      SettlementTypeId = _hierarchy.SettlementTypeId,
      Name = "Otra"
    };
    await TestData.SaveAsync(other).ConfigureAwait(false);
    var streets = Enumerable.Range(1, 11).Select(number => Create(_hierarchy.SettlementId, $"Calle {number:00}"));
    await TestData.SaveAsync([.. streets, Create(other.Id, "Juárez")]).ConfigureAwait(false);
  }

  [Test]
  public async Task ReturnsTheStreetsOfTheSettlementAsync()
  {
    var response = await GetChildrenAsync(_hierarchy.SettlementId).ConfigureAwait(false);

    AssertFirstPageOfTwelve(response, "Av. Juárez");
    AssertOnlyIdAndName(response);
  }

  [TestCase("Juár")]
  [TestCase("juar")]
  public async Task FiltersByNameWithinTheSettlementAsync(string name)
  {
    var response = await GetChildrenAsync(_hierarchy.SettlementId, name).ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(new[] { "Av. Juárez" }));
  }

  private static Street Create(long settlementId, string name) => new() { SettlementId = settlementId, Name = name };
}
