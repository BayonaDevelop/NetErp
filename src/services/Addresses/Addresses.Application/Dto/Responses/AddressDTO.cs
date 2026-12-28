namespace Addresses.Application.AddressManagement.GetAddressById;

public sealed record AddressDTO
{
  public required long Id { get; init; }
  public required int CountryId { get; init; }
  public required long StateId { get; init; }
  public required long MunicipalityId { get; init; }
  public required long LocalityId { get; init; }
  public required long SettlementId { get; init; }
  public required string SettlementName { get; init; }
  public required int SettlementTypeId { get; init; }
  public required string? SettlementTypeName { get; init; }
  public required long StreetId { get; init; }
  public required string StreetName { get; init; }
  public required long? StreetAId { get; init; }
  public required string? StreetAName { get; init; }
  public required long? StreetBId { get; init; }
  public required string? StreetBName { get; init; }
  public required string? ZipCode { get; init; }
  public required string? InternalNumber { get; init; }
  public required string? ExternalNumber { get; init; }
  public required string? Indications { get; init; }
}
