using Addresses.Domain.Entities;
using Addresses.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Addresses.Test.Integration;

public abstract class CreateAddressTestBase : ApiTestBase
{
  protected const string ExistingStreet = "Av. Juárez";
  protected const string ExistingSettlement = "Americana";

  protected Hierarchy Hierarchy { get; private set; } = null!;

  [SetUp]
  public async Task CreateHierarchyAsync()
  {
    Hierarchy = await TestData.CreateHierarchyAsync().ConfigureAwait(false);
  }

  protected Dictionary<string, object?> StreetBody(
    string name = ExistingStreet, string settlementName = ExistingSettlement, int? settlementTypeId = null) => new()
    {
      ["name"] = name,
      ["settlement_name"] = settlementName,
      ["settlement_type_id"] = settlementTypeId ?? Hierarchy.SettlementTypeId,
      ["locality_id"] = Hierarchy.LocalityId
    };

  protected static Dictionary<string, object?> AddressBody(
    object? street, string? zipCode = TestData.ZipCode, object? streetA = null, object? streetB = null) => new()
    {
      ["zip_code"] = zipCode,
      ["internal_number"] = "4B",
      ["external_number"] = "123",
      ["indications"] = "Portón negro",
      ["street"] = street,
      ["street_a"] = streetA,
      ["street_b"] = streetB
    };

  protected static async Task<Address> LoadAddressAsync(ApiResponse response)
  {
    var id = response.Body.GetProperty("id").GetInt64();
    return await QueryAsync(context => context.Addresses
      .Include(address => address.Street.Settlement)
      .Include(address => address.StreetA!.Settlement)
      .Include(address => address.StreetB!.Settlement)
      .SingleAsync(address => address.Id == id, CancellationToken.None)).ConfigureAwait(false);
  }

  protected static async Task AssertCountsAsync(int settlements, int streets, int addresses)
  {
    var counts = await QueryAsync(async context => new[]
    {
      await context.Settlements.CountAsync(CancellationToken.None).ConfigureAwait(false),
      await context.Streets.CountAsync(CancellationToken.None).ConfigureAwait(false),
      await context.Addresses.CountAsync(CancellationToken.None).ConfigureAwait(false)
    }).ConfigureAwait(false);

    Assert.That(counts, Is.EqualTo(new[] { settlements, streets, addresses }), "colonias, calles, direcciones");
  }

  private static async Task<T> QueryAsync<T>(Func<AddressesDbContext, Task<T>> query)
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      return await query(context).ConfigureAwait(false);
    }
  }
}
