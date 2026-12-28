using System.ComponentModel.DataAnnotations;
using Addresses.Application.Common;

namespace Addresses.Application.Dto.Requests;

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
