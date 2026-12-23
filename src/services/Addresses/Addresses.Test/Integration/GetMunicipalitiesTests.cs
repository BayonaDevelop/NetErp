using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU3")]
public sealed class GetMunicipalitiesTests : ChildCatalogTestBase
{
  private const long OtherStateId = 15;

  protected override string Path => "/municipalities";

  protected override string ParentParameter => "state_id";

  [OneTimeSetUp]
  public async Task CreateMunicipalitiesAsync()
  {
    await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    var otherState = TestData.CreateState(OtherStateId, TestData.CountryId, "Otro");
    await TestData.SaveAsync([otherState], CancellationToken.None).ConfigureAwait(false);
    var municipalities = Enumerable.Range(1, TotalChildren - 2)
      .Select(number => Create(TestData.StateId, $"Municipio {number:00}"));
    await TestData.SaveAsync(
        [.. municipalities, Create(TestData.StateId, "Zapopan"), Create(OtherStateId, "Zapotlán")],
        CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  [Category("CA05")]
  public async Task ReturnsTheMunicipalitiesOfTheStateAsync() =>
    await AssertPagesOfTwelveAsync(TestData.StateId, "Guadalajara", "id", "name").ConfigureAwait(false);

  [Test]
  [Category("CA06")]
  public async Task FiltersByNameWithinTheStateAsync()
  {
    var response = await GetChildrenAsync(TestData.StateId, CancellationToken.None, "Zap").ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(["Zapopan"]));
  }

  private static Municipality Create(long stateId, string name) => new() { CityId = stateId, Code = 1, Name = name };
}
