using Addresses.Domain.Entities;
using Addresses.Domain.Repositories;
using Addresses.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Addresses.Infrastructure.Repositories;

public sealed class AddressRepository(AddressesDbContext context) : IAddressRepository
{
  public async Task<Settlement?> FindSettlementAsync(
    string name, long localityId, string? zipCode, CancellationToken cancellationToken) =>
    await SettlementsNamed(name, localityId)
      .Where(settlement => (settlement.ZipCode ?? string.Empty).Trim().CompareTo(zipCode ?? string.Empty) == 0)
      .FirstOrDefaultAsync(cancellationToken)
      .ConfigureAwait(false);

  public async Task<Settlement?> FindSettlementWithAnyZipCodeAsync(
    string name, long localityId, CancellationToken cancellationToken) =>
    await SettlementsNamed(name, localityId).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);

  public async Task<Street?> FindStreetAsync(
    string name, long settlementId, CancellationToken cancellationToken) =>
    await context.Streets
      .Where(street => street.SettlementId == settlementId && street.Name.Trim().CompareTo(name) == 0)
      .OrderBy(street => street.Id)
      .FirstOrDefaultAsync(cancellationToken)
      .ConfigureAwait(false);

  public async Task<IReadOnlyList<Address>> FindSimilarAsync(
    Address address, CancellationToken cancellationToken)
  {
    var zipCode = address.ZipCode ?? string.Empty;
    var internalNumber = address.InternalNumber ?? string.Empty;
    var externalNumber = address.ExternalNumber ?? string.Empty;
    return await context.Addresses
      .AsNoTracking()
      .Where(item => item.StreetId == address.StreetId
        && item.StreetAId == address.StreetAId
        && item.StreetBId == address.StreetBId
        && (item.ZipCode ?? string.Empty).Trim().CompareTo(zipCode) == 0
        && (item.InternalNumber ?? string.Empty).Trim().CompareTo(internalNumber) == 0
        && (item.ExternalNumber ?? string.Empty).Trim().CompareTo(externalNumber) == 0)
      .OrderBy(item => item.Id)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task AddAsync(Address address, CancellationToken cancellationToken)
  {
    Street?[] streets = [address.Street, address.StreetA, address.StreetB];
    List<Street> newStreets = [.. streets.OfType<Street>().Where(street => street.Id == 0).Distinct()];
    List<Settlement> newSettlements =
    [
      .. newStreets
        .Select(street => street.Settlement)
        .Where(settlement => settlement.Id == 0)
        .Distinct()
    ];

    if (context.Database.CurrentTransaction is not null)
    {
      await InsertAllAsync().ConfigureAwait(false);
      return;
    }

    var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
      await InsertAllAsync().ConfigureAwait(false);
      await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    async Task InsertAllAsync()
    {
      await InsertAsync(newSettlements, cancellationToken).ConfigureAwait(false);
      await InsertAsync(newStreets, cancellationToken).ConfigureAwait(false);
      await InsertAsync([address], cancellationToken).ConfigureAwait(false);
    }
  }

  public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken) =>
    await context.Addresses.Where(address => address.Id == id).ExecuteDeleteAsync(cancellationToken)
      .ConfigureAwait(false) > 0;

  public async Task<AddressHierarchy?> GetHierarchyAsync(long addressId, CancellationToken cancellationToken) =>
    await context.Addresses
      .AsNoTracking()
      .Where(address => address.Id == addressId)
      .LeftJoin(
        context.Streets,
        address => address.StreetId,
        street => street.Id,
        (address, street) => new { address, street })
      .LeftJoin(
        context.Settlements,
        item => item.street!.SettlementId,
        settlement => settlement.Id,
        (item, settlement) => new { item.address, item.street, settlement })
      .LeftJoin(
        context.SettlementTypes,
        item => item.settlement!.SettlementTypeId,
        settlementType => settlementType.Id,
        (item, settlementType) => new { item.address, item.street, item.settlement, settlementType })
      .LeftJoin(
        context.Localities,
        item => item.settlement!.LocalityId,
        locality => locality.Id,
        (item, locality) => new { item.address, item.street, item.settlement, item.settlementType, locality })
      .LeftJoin(
        context.Municipalities,
        item => item.locality!.MunicipalityId,
        municipality => municipality.Id,
        (item, municipality) => new
        {
          item.address,
          item.street,
          item.settlement,
          item.settlementType,
          item.locality,
          municipality
        })
      .LeftJoin(
        context.Cities,
        item => item.municipality!.CityId,
        state => state.Id,
        (item, state) => new
        {
          item.address,
          item.street,
          item.settlement,
          item.settlementType,
          item.locality,
          item.municipality,
          state
        })
      .LeftJoin(
        context.Countries,
        item => item.state!.CountryId,
        country => country.Id,
        (item, country) => new AddressHierarchy(
          item.address,
          item.street!.Name,
          item.address.StreetA!.Name,
          item.address.StreetB!.Name,
          (long?)item.settlement!.Id,
          item.settlement!.Name,
          (int?)item.settlement!.SettlementTypeId,
          item.settlementType!.Name,
          (long?)item.locality!.Id,
          (long?)item.municipality!.Id,
          (long?)item.state!.Id,
          (int?)country!.Id))
      .FirstOrDefaultAsync(cancellationToken)
      .ConfigureAwait(false);

  private async Task InsertAsync<T>(IReadOnlyCollection<T> entities, CancellationToken cancellationToken)
    where T : class
  {
    context.Set<T>().AddRange(entities);
    await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  private IQueryable<Settlement> SettlementsNamed(string name, long localityId) =>
    context.Settlements
      .Where(settlement => settlement.LocalityId == localityId && settlement.Name.Trim().CompareTo(name) == 0)
      .OrderBy(settlement => settlement.Id);
}
