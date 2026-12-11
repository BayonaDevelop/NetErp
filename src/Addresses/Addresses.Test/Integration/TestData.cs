using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

public static class TestData
{
  public const int CountryId = 1;
  public const long StateId = 14;
  public const string ZipCode = "44160";

  public static Country CreateCountry(int id, string name, string? flag = null) =>
    new() { Id = id, Code = id, Name = name, Flag = flag };

  public static City CreateState(long id, int countryId, string name, string? coatOfArms = null) =>
    new() { Id = id, CountryId = countryId, Code = (int)id, Name = name, CoatOfArms = coatOfArms };

  public static async Task<Hierarchy> CreateHierarchyAsync()
  {
    await SqlServerFixture.ResetAsync().ConfigureAwait(false);

    var type = new SettlementType { Name = "Colonia" };
    var locality = new Locality
    {
      Code = 1,
      Name = "Guadalajara",
      IsUrban = true,
      Municipality = new Municipality
      {
        Code = 39,
        Name = "Guadalajara",
        City = CreateState(StateId, CountryId, "Jalisco")
      }
    };
    locality.Municipality.City.Country = CreateCountry(CountryId, "México");
    var street = new Street
    {
      Name = "Av. Juárez",
      Settlement = new Settlement { Name = "Americana", ZipCode = ZipCode, SettlementType = type, Locality = locality }
    };

    await SaveAsync(street).ConfigureAwait(false);
    return new Hierarchy(
      type.Id, locality.MunicipalityId, locality.Id, street.SettlementId, street.Id);
  }

  public static async Task SaveAsync(params object[] entities)
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      context.AddRange(entities);
      await context.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
    }
  }
}

public sealed record Hierarchy(
  int SettlementTypeId, long MunicipalityId, long LocalityId, long SettlementId, long StreetId);
