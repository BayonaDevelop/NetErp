using System.Net;
using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU5")]
public sealed class GetSettlementTypesTests : ApiTestBase
{
  private const string Path = "/settlement-types";

  [OneTimeSetUp]
  public async Task CreateSettlementTypesAsync()
  {
    await SqlServerFixture.ResetAsync(CancellationToken.None).ConfigureAwait(false);
    var types = Enumerable.Range(1, 11).Select(number => new SettlementType { Name = $"Tipo {number:00}" });
    await TestData.SaveAsync([.. types, new SettlementType { Name = "Fraccionamiento" }], CancellationToken.None)
      .ConfigureAwait(false);
  }

  [Test]
  [Category("CA09")]
  [Category("FR-005")]
  public async Task ReturnsEveryTypeWithoutPagingAsync()
  {
    var response = await GetAsync(Path, CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Names, Has.Length.EqualTo(12).And.Ordered);
      Assert.That(response.Pagination, Is.Null);
      Assert.That(
        response.Body[0].EnumerateObject().Select(property => property.Name), Is.EquivalentTo(["id", "name"]));
    });
  }

  [TestCase("Frac", (string[])["Fraccionamiento"], Category = "CA10")]
  [TestCase("zzz", (string[])[])]
  public async Task FiltersByPartOfTheNameAsync(string name, string[] expected)
  {
    var response = await GetAsync($"{Path}?name={name}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Names, Is.EqualTo(expected));
  }
}
