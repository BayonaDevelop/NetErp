using System.ComponentModel.DataAnnotations;
using Addresses.Application.Text;

namespace Addresses.Application.AddressManagement.CreateAddress;

public sealed record AddressStreetDTO
{
  [Required]
  public string? Name { get; init => field = value.TrimToNull(); }

  [Required]
  public string? SettlementName { get; init => field = value.TrimToNull(); }

  [Required]
  public int? SettlementTypeId { get; init; }

  [Required]
  public long? LocalityId { get; init; }
}
