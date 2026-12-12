using System.Net;
using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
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
  public async Task ReturnsEveryTypeWithoutPagingAsync()
  {
    var response = await GetAsync(Path, CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(response.Names, Has.Length.EqualTo(12).And.Ordered);
      Assert.That(response.Pagination, Is.Null);
      Assert.That(response.Body[0].GetProperty("id").GetInt32(), Is.Positive);
    });
  }

  [TestCase("Frac", (string[])["Fraccionamiento"])]
  [TestCase("zzz", (string[])[])]
  public async Task FiltersByPartOfTheNameAsync(string name, string[] expected)
  {
    var response = await GetAsync($"{Path}?name={name}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Names, Is.EqualTo(expected));
  }
}
