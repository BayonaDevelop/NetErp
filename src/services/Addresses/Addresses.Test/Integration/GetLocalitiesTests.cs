using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class GetLocalitiesTests : ChildCatalogTestBase
{
  private Hierarchy _hierarchy = null!;

  protected override string Path => "/localities";

  protected override string ParentParameter => "municipality_id";

  [OneTimeSetUp]
  public async Task CreateLocalitiesAsync()
  {
    _hierarchy = await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    var other = new Municipality { CityId = TestData.StateId, Code = 2, Name = "Otro" };
    await TestData.SaveAsync([other], CancellationToken.None).ConfigureAwait(false);
    var localities = Enumerable.Range(1, 10).Select(number => Create(_hierarchy.MunicipalityId, $"Localidad {number:00}"));
    await TestData.SaveAsync(
      [.. localities, Create(_hierarchy.MunicipalityId, "Zona Centro"), Create(other.Id, "Centro")],
      CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  public async Task ReturnsTheLocalitiesOfTheMunicipalityAsync()
  {
    var response = await GetChildrenAsync(_hierarchy.MunicipalityId, CancellationToken.None).ConfigureAwait(false);

    AssertFirstPageOfTwelve(response, "Guadalajara");
    AssertOnlyIdAndName(response);
  }

  [Test]
  public async Task FiltersByNameWithinTheMunicipalityAsync()
  {
    var response = await GetChildrenAsync(_hierarchy.MunicipalityId, CancellationToken.None, "Centro")
      .ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(["Zona Centro"]));
  }

  private static Locality Create(long municipalityId, string name) =>
    new() { MunicipalityId = municipalityId, Code = 1, Name = name };
}
