namespace Company.Application.Contracts;

public sealed record AddressStreetDataDTO(
  string? Name, string? SettlementName, int? SettlementTypeId, long? LocalityId);
