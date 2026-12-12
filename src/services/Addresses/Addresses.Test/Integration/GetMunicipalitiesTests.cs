using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class GetMunicipalitiesTests : ChildCatalogTestBase
{
  private const long OtherStateId = 15;

  protected override string Path => "/municipalities";

  protected override string ParentParameter => "state_id";

  [OneTimeSetUp]
  public async Task CreateMunicipalitiesAsync()
  {
    await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    await TestData.SaveAsync([TestData.CreateState(OtherStateId, TestData.CountryId, "Otro")], CancellationToken.None)
      .ConfigureAwait(false);
    var municipalities = Enumerable.Range(1, 10).Select(number => Create(TestData.StateId, $"Municipio {number:00}"));
    await TestData.SaveAsync(
      [.. municipalities, Create(TestData.StateId, "Zapopan"), Create(OtherStateId, "Zapotlán")],
      CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  public async Task ReturnsTheMunicipalitiesOfTheStateAsync()
  {
    var response = await GetChildrenAsync(TestData.StateId, CancellationToken.None).ConfigureAwait(false);

    AssertFirstPageOfTwelve(response, "Guadalajara");
    AssertOnlyIdAndName(response);
  }

  [Test]
  public async Task FiltersByNameWithinTheStateAsync()
  {
    var response = await GetChildrenAsync(TestData.StateId, CancellationToken.None, "Zap").ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(["Zapopan"]));
  }

  private static Municipality Create(long stateId, string name) => new() { CityId = stateId, Code = 1, Name = name };
}
