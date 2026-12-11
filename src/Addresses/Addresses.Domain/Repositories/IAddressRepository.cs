using Addresses.Domain.Entities;

namespace Addresses.Domain.Repositories;

public interface IAddressRepository
{
  Task<Settlement?> FindSettlementAsync(
    string name, long localityId, string? zipCode, CancellationToken cancellationToken);

  Task<Settlement?> FindSettlementWithAnyZipCodeAsync(
    string name, long localityId, CancellationToken cancellationToken);

  Task<Street?> FindStreetAsync(string name, long settlementId, CancellationToken cancellationToken);

  Task<IReadOnlyList<Address>> FindSimilarAsync(Address address, CancellationToken cancellationToken);

  Task AddAsync(Address address, CancellationToken cancellationToken);

  Task<AddressHierarchy?> GetHierarchyAsync(long addressId, CancellationToken cancellationToken);
}
