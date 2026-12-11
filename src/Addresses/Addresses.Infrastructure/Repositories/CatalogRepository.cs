using Addresses.Domain.Entities;
using Addresses.Domain.Repositories;
using Addresses.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Addresses.Infrastructure.Repositories;

public sealed class CatalogRepository(AddressesDbContext context) : ICatalogRepository
{
  public async Task<PagedResult<Country>> SearchCountriesAsync(
    CatalogSearch search, CancellationToken cancellationToken) =>
    await context.Countries
      .AsNoTracking()
      .FilterByName(search.Name)
      .OrderBy(country => country.Name)
      .ThenBy(country => country.Id)
      .ToPageAsync(search, cancellationToken)
      .ConfigureAwait(false);

  public async Task<PagedResult<City>> SearchCitiesAsync(
    int countryId, CatalogSearch search, CancellationToken cancellationToken) =>
    await context.Cities
      .AsNoTracking()
      .Where(city => city.CountryId == countryId)
      .FilterByName(search.Name)
      .OrderBy(city => city.Name)
      .ThenBy(city => city.Id)
      .ToPageAsync(search, cancellationToken)
      .ConfigureAwait(false);

  public async Task<PagedResult<Municipality>> SearchMunicipalitiesAsync(
    long cityId, CatalogSearch search, CancellationToken cancellationToken) =>
    await context.Municipalities
      .AsNoTracking()
      .Where(municipality => municipality.CityId == cityId)
      .FilterByName(search.Name)
      .OrderBy(municipality => municipality.Name)
      .ThenBy(municipality => municipality.Id)
      .ToPageAsync(search, cancellationToken)
      .ConfigureAwait(false);

  public async Task<PagedResult<Locality>> SearchLocalitiesAsync(
    long municipalityId, CatalogSearch search, CancellationToken cancellationToken) =>
    await context.Localities
      .AsNoTracking()
      .Where(locality => locality.MunicipalityId == municipalityId)
      .FilterByName(search.Name)
      .OrderBy(locality => locality.Name)
      .ThenBy(locality => locality.Id)
      .ToPageAsync(search, cancellationToken)
      .ConfigureAwait(false);

  public async Task<PagedResult<Settlement>> SearchSettlementsAsync(
    long localityId, CatalogSearch search, CancellationToken cancellationToken) =>
    await context.Settlements
      .AsNoTracking()
      .Where(settlement => settlement.LocalityId == localityId)
      .FilterByName(search.Name)
      .OrderBy(settlement => settlement.Name)
      .ThenBy(settlement => settlement.Id)
      .ToPageAsync(search, cancellationToken)
      .ConfigureAwait(false);

  public async Task<PagedResult<Street>> SearchStreetsAsync(
    long settlementId, CatalogSearch search, CancellationToken cancellationToken) =>
    await context.Streets
      .AsNoTracking()
      .Where(street => street.SettlementId == settlementId)
      .FilterByName(search.Name)
      .OrderBy(street => street.Name)
      .ThenBy(street => street.Id)
      .ToPageAsync(search, cancellationToken)
      .ConfigureAwait(false);

  public async Task<IReadOnlyList<SettlementType>> SearchSettlementTypesAsync(
    string? name, CancellationToken cancellationToken) =>
    await context.SettlementTypes
      .AsNoTracking()
      .FilterByName(name)
      .OrderBy(settlementType => settlementType.Name)
      .ThenBy(settlementType => settlementType.Id)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

  public async Task<bool> LocalityExistsAsync(long localityId, CancellationToken cancellationToken) =>
    await context.Localities
      .AnyAsync(locality => locality.Id == localityId, cancellationToken)
      .ConfigureAwait(false);

  public async Task<bool> SettlementTypeExistsAsync(int settlementTypeId, CancellationToken cancellationToken) =>
    await context.SettlementTypes
      .AnyAsync(settlementType => settlementType.Id == settlementTypeId, cancellationToken)
      .ConfigureAwait(false);
}
