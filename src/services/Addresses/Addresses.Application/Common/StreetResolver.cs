using Addresses.Application.Dto.Requests;
using Addresses.Domain.Entities;
using Addresses.Domain.Repositories;

namespace Addresses.Application.Common;

/// <summary>
/// Busca las calles de una petición y prepara las que no existen, sin repetir las que ya preparó.
/// </summary>
internal sealed class StreetResolver(IAddressRepository repository)
{
  private readonly List<Settlement> _newSettlements = [];
  private readonly List<Street> _newStreets = [];

  public bool HasNewStreets => _newStreets.Count > 0;

  public async Task<Street> ResolveMainAsync(
    AddressStreetDTO street, string? zipCode, CancellationToken cancellationToken)
  {
    var settlement = await repository
      .FindSettlementAsync(street.SettlementName!, street.LocalityId!.Value, zipCode, cancellationToken)
      .ConfigureAwait(false);
    return await ResolveStreetAsync(street, settlement ?? CreateSettlement(street, zipCode), cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<Street?> ResolveReferenceAsync(AddressStreetDTO? street, CancellationToken cancellationToken)
  {
    if (street is null)
    {
      return null;
    }

    var settlement = await repository
      .FindSettlementWithAnyZipCodeAsync(street.SettlementName!, street.LocalityId!.Value, cancellationToken)
      .ConfigureAwait(false);
    settlement ??= _newSettlements.Find(item =>
      item.LocalityId == street.LocalityId && HaveSameName(item.Name, street.SettlementName));
    return await ResolveStreetAsync(
      street, settlement ?? CreateSettlement(street, zipCode: null), cancellationToken).ConfigureAwait(false);
  }

  private async Task<Street> ResolveStreetAsync(
    AddressStreetDTO street, Settlement settlement, CancellationToken cancellationToken)
  {
    var existing = settlement.Id == 0
      ? null
      : await repository.FindStreetAsync(street.Name!, settlement.Id, cancellationToken).ConfigureAwait(false);
    return existing
      ?? _newStreets.Find(item =>
        ReferenceEquals(item.Settlement, settlement) && HaveSameName(item.Name, street.Name))
      ?? CreateStreet(street, settlement);
  }

  private Settlement CreateSettlement(AddressStreetDTO street, string? zipCode)
  {
    var settlement = new Settlement
    {
      Name = street.SettlementName!,
      LocalityId = street.LocalityId!.Value,
      SettlementTypeId = street.SettlementTypeId!.Value,
      ZipCode = zipCode
    };
    _newSettlements.Add(settlement);
    return settlement;
  }

  private Street CreateStreet(AddressStreetDTO street, Settlement settlement)
  {
    var newStreet = new Street { Name = street.Name!, Settlement = settlement };
    _newStreets.Add(newStreet);
    return newStreet;
  }

  // Los nombres se comparan sin distinguir mayúsculas (FR-013), igual que la intercalación de la base.
  private static bool HaveSameName(string? first, string? second) =>
    string.Compare(first, second, StringComparison.OrdinalIgnoreCase) == 0;
}
