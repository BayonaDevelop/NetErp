using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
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
    var settlements = Enumerable.Range(1, 9).Select(number => Create(_hierarchy.LocalityId, $"Colonia {number:00}"));
    await TestData.SaveAsync(
      [.. settlements,
        Create(_hierarchy.LocalityId, "Providencia", "44630"),
        Create(_hierarchy.LocalityId, "Providencia", "44639"),
        Create(other.Id, "Americana Norte")],
      CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  public async Task ReturnsTheSettlementsOfTheLocalityAsync()
  {
    var response = await GetChildrenAsync(_hierarchy.LocalityId, CancellationToken.None).ConfigureAwait(false);

    AssertFirstPageOfTwelve(response, "Americana");
    AssertOnlyIdAndName(response);
  }

  [Test]
  public async Task FiltersByNameWithinTheLocalityAsync()
  {
    var response = await GetChildrenAsync(_hierarchy.LocalityId, CancellationToken.None, "Amer").ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(["Americana"]));
  }

  [Test]
  public async Task RepeatedSettlementsAreSeparateResultsAsync()
  {
    var response = await GetChildrenAsync(_hierarchy.LocalityId, CancellationToken.None, "Providencia")
      .ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Names, Is.EqualTo(["Providencia", "Providencia"]));
      Assert.That(response.Body.EnumerateArray().Select(item => item.GetProperty("id").GetInt64()), Is.Unique);
    });
  }

  private Settlement Create(long localityId, string name, string? zipCode = null) => new()
  {
    LocalityId = localityId,
    SettlementTypeId = _hierarchy.SettlementTypeId,
    Name = name,
    ZipCode = zipCode
  };
}
