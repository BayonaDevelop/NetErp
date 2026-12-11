using Addresses.Domain.Entities;

namespace Addresses.Domain.Repositories;

/// <summary>
/// Dirección con los identificadores de su jerarquía. Un nivel nulo indica datos inconsistentes.
/// </summary>
public sealed record AddressHierarchy(
  Address Address,
  long? SettlementId,
  int? SettlementTypeId,
  long? LocalityId,
  long? MunicipalityId,
  long? StateId,
  int? CountryId);
