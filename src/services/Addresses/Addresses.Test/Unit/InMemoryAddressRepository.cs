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
    return await Task.Run(
      () => Settlements.FirstOrDefault(item =>
        AreEqual(item.Name, name) && item.LocalityId == localityId && AreEqual(item.ZipCode, zipCode)),
      cancellationToken).ConfigureAwait(false);
  }

  public async Task<Settlement?> FindSettlementWithAnyZipCodeAsync(
    string name, long localityId, CancellationToken cancellationToken)
  {
    RequestedSettlements.Add(name);
    return await Task.Run(
      () => Settlements.FirstOrDefault(item =>
        AreEqual(item.Name, name) && item.LocalityId == localityId),
      cancellationToken).ConfigureAwait(false);
  }

  public async Task<Street?> FindStreetAsync(string name, long settlementId, CancellationToken cancellationToken) =>
    await Task.Run(
      () => Streets.FirstOrDefault(item =>
        AreEqual(item.Name, name) && item.SettlementId == settlementId),
      cancellationToken).ConfigureAwait(false);

  public async Task<IReadOnlyList<Address>> FindSimilarAsync(Address address, CancellationToken cancellationToken)
  {
    SimilarSearches++;
    return await Task.Run(() => Addresses, cancellationToken).ConfigureAwait(false);
  }

  public async Task AddAsync(Address address, CancellationToken cancellationToken)
  {
    Added = address;
    address.Id = await Task.Run(() => NewAddressId, cancellationToken).ConfigureAwait(false);
  }

  public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken) =>
    await Task.Run(bool () => throw new NotSupportedException(), cancellationToken).ConfigureAwait(false);

  public async Task<AddressHierarchy?> GetHierarchyAsync(long addressId, CancellationToken cancellationToken) =>
    await Task.Run(AddressHierarchy? () => throw new NotSupportedException(), cancellationToken).ConfigureAwait(false);

  private static bool AreEqual(string? first, string? second) =>
    string.Compare(first, second, StringComparison.Ordinal) == 0;
}
