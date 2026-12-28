using System.ComponentModel.DataAnnotations;
using Company.Application.Contracts;

namespace Company.Application.Registration;

public sealed record CompanyAddressStreetDTO
{
  [Required]
  public string? Name { get; init; }

  [Required]
  public string? SettlementName { get; init; }

  [Required]
  public int? SettlementTypeId { get; init; }

  [Required]
  public long? LocalityId { get; init; }

  public AddressStreetDataDTO ToMessage() => new(Name, SettlementName, SettlementTypeId, LocalityId);
}
