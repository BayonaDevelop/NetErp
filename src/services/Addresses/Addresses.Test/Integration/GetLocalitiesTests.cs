using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU4")]
public sealed class GetLocalitiesTests : ChildCatalogTestBase
{
  private long _municipalityId;

  protected override string Path => "/localities";

  protected override string ParentParameter => "municipality_id";

  [OneTimeSetUp]
  public async Task CreateLocalitiesAsync()
  {
    var hierarchy = await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    _municipalityId = hierarchy.MunicipalityId;
    var other = new Municipality { CityId = TestData.StateId, Code = 2, Name = "Otro" };
    await TestData.SaveAsync([other], CancellationToken.None).ConfigureAwait(false);
    var localities = Enumerable.Range(1, TotalChildren - 2)
      .Select(number => Create(_municipalityId, $"Localidad {number:00}"));
    await TestData.SaveAsync(
        [.. localities, Create(_municipalityId, "Zona Centro"), Create(other.Id, "Centro")], CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  [Category("CA07")]
  public async Task ReturnsTheLocalitiesOfTheMunicipalityAsync() =>
    await AssertPagesOfTwelveAsync(_municipalityId, "Guadalajara", "id", "name").ConfigureAwait(false);

  [Test]
  [Category("CA08")]
  public async Task FiltersByNameWithinTheMunicipalityAsync()
  {
    var response = await GetChildrenAsync(_municipalityId, CancellationToken.None, "Centro").ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(["Zona Centro"]));
  }

  private static Locality Create(long municipalityId, string name) =>
    new() { MunicipalityId = municipalityId, Code = 1, Name = name };
}
