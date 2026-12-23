using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU6")]
public sealed class GetSettlementsTests : ChildCatalogTestBase
{
  private Hierarchy _hierarchy = null!;

  protected override string Path => "/settlements";

  protected override string ParentParameter => "locality_id";

  [OneTimeSetUp]
  public async Task CreateSettlementsAsync()
  {
    _hierarchy = await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    var other = new Locality { MunicipalityId = _hierarchy.MunicipalityId, Code = 2, Name = "Otra" };
    await TestData.SaveAsync([other], CancellationToken.None).ConfigureAwait(false);
    var settlements = Enumerable.Range(1, TotalChildren - 3)
      .Select(number => Create(_hierarchy.LocalityId, $"Colonia {number:00}"));
    await TestData.SaveAsync(
        [
          .. settlements,
          Create(_hierarchy.LocalityId, "Providencia", "44630"),
          Create(_hierarchy.LocalityId, "Providencia", "44639"),
          Create(other.Id, "Americana Norte")
        ],
        CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  [Category("CA11")]
  public async Task ReturnsTheSettlementsOfTheLocalityAsync() =>
    await AssertPagesOfTwelveAsync(_hierarchy.LocalityId, TestData.SettlementName, "id", "name").ConfigureAwait(false);

  [Test]
  [Category("CA12")]
  public async Task FiltersByNameWithinTheLocalityAsync()
  {
    var response = await GetChildrenAsync(_hierarchy.LocalityId, CancellationToken.None, "Amer").ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo([TestData.SettlementName]));
  }

  [Test]
  public async Task SettlementsThatOnlyDifferInTheZipCodeAreSeparateResultsAsync()
  {
    var response = await GetChildrenAsync(_hierarchy.LocalityId, CancellationToken.None, "Providencia")
      .ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(["Providencia", "Providencia"]));
    Assert.That(response.Body.EnumerateArray().Select(item => item.GetProperty("id").GetInt64()), Is.Unique);
  }

  private Settlement Create(long localityId, string name, string? zipCode = null) => new()
  {
    LocalityId = localityId,
    SettlementTypeId = _hierarchy.SettlementTypeId,
    Name = name,
    ZipCode = zipCode
  };
}
