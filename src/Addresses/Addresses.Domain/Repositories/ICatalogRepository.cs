using Addresses.Domain.Entities;

namespace Addresses.Domain.Repositories;

public interface ICatalogRepository
{
  Task<PagedResult<Country>> SearchCountriesAsync(CatalogSearch search, CancellationToken cancellationToken);

  Task<PagedResult<City>> SearchCitiesAsync(
    int countryId, CatalogSearch search, CancellationToken cancellationToken);

  Task<PagedResult<Municipality>> SearchMunicipalitiesAsync(
    long cityId, CatalogSearch search, CancellationToken cancellationToken);

  Task<PagedResult<Locality>> SearchLocalitiesAsync(
    long municipalityId, CatalogSearch search, CancellationToken cancellationToken);

  Task<PagedResult<Settlement>> SearchSettlementsAsync(
    long localityId, CatalogSearch search, CancellationToken cancellationToken);

  Task<PagedResult<Street>> SearchStreetsAsync(
    long settlementId, CatalogSearch search, CancellationToken cancellationToken);

  Task<IReadOnlyList<SettlementType>> SearchSettlementTypesAsync(string? name, CancellationToken cancellationToken);

  Task<bool> LocalityExistsAsync(long localityId, CancellationToken cancellationToken);

  Task<bool> SettlementTypeExistsAsync(int settlementTypeId, CancellationToken cancellationToken);
}
