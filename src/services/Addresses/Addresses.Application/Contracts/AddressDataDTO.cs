namespace Addresses.Application.Contracts;

public sealed record AddressDataDTO(
  string? ZipCode,
  string? InternalNumber,
  string? ExternalNumber,
  string? Indications,
  AddressStreetDataDTO? Street,
  AddressStreetDataDTO? StreetA,
  AddressStreetDataDTO? StreetB);
