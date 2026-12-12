using Addresses.Domain.Entities;

namespace Addresses.Domain.Repositories;

/// <summary>
/// Dirección con los identificadores de su jerarquía y los nombres de sus calles, colonia y tipo de asentamiento.
/// Un nivel nulo indica datos inconsistentes. Los nombres del tipo de asentamiento y de las calles A y B no se revisan:
/// son nulos si no existen.
/// </summary>
public sealed record AddressHierarchy(
  Address Address,
  string? StreetName,
  string? StreetAName,
  string? StreetBName,
  long? SettlementId,
  string? SettlementName,
  int? SettlementTypeId,
  string? SettlementTypeName,
  long? LocalityId,
  long? MunicipalityId,
  long? StateId,
  int? CountryId);
