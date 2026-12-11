using Addresses.Domain.Entities;
using Addresses.Domain.Repositories;

namespace Addresses.Test.Unit;

internal sealed class InMemoryAddressRepository : IAddressRepository
{
  public const long NewAddressId = 500;

  public List<Settlement> Settlements { get; } = [];

  public List<Street> Streets { get; } = [];

  public List<Address> Addresses { get; } = [];

  public List<string> RequestedSettlements { get; } = [];

  public int SimilarSearches { get; private set; }

  public Address? Added { get; private set; }

  public async Task<Settlement?> FindSettlementAsync(
    string name, long localityId, string? zipCode, CancellationToken cancellationToken)
  {
    RequestedSettlements.Add(name);
    return await Task.FromResult(Settlements.FirstOrDefault(item =>
      AreEqual(item.Name, name) && item.LocalityId == localityId && AreEqual(item.ZipCode, zipCode)))
      .ConfigureAwait(false);
  }

  public async Task<Settlement?> FindSettlementWithAnyZipCodeAsync(
    string name, long localityId, CancellationToken cancellationToken)
  {
    RequestedSettlements.Add(name);
    return await Task.FromResult(Settlements.FirstOrDefault(item =>
      AreEqual(item.Name, name) && item.LocalityId == localityId)).ConfigureAwait(false);
  }

  public async Task<Street?> FindStreetAsync(string name, long settlementId, CancellationToken cancellationToken) =>
    await Task.FromResult(Streets.FirstOrDefault(item =>
      AreEqual(item.Name, name) && item.SettlementId == settlementId)).ConfigureAwait(false);

  public async Task<IReadOnlyList<Address>> FindSimilarAsync(Address address, CancellationToken cancellationToken)
  {
    SimilarSearches++;
    return await Task.FromResult(Addresses).ConfigureAwait(false);
  }

  public async Task AddAsync(Address address, CancellationToken cancellationToken)
  {
    Added = address;
    address.Id = await Task.FromResult(NewAddressId).ConfigureAwait(false);
  }

  public async Task<AddressHierarchy?> GetHierarchyAsync(long addressId, CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  private static bool AreEqual(string? first, string? second) =>
    string.Compare(first, second, StringComparison.Ordinal) == 0;
}
