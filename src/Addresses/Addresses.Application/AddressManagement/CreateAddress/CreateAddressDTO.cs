using System.ComponentModel.DataAnnotations;
using Addresses.Application.Text;

namespace Addresses.Application.AddressManagement.CreateAddress;

public sealed record CreateAddressDTO
{
  public const int ZipCodeMaximumLength = 15;
  public const int NumberMaximumLength = 10;

  [MaxLength(ZipCodeMaximumLength)]
  public string? ZipCode { get; init => field = value.TrimToNull(); }

  [MaxLength(NumberMaximumLength)]
  public string? InternalNumber { get; init => field = value.TrimToNull(); }

  [MaxLength(NumberMaximumLength)]
  public string? ExternalNumber { get; init => field = value.TrimToNull(); }

  public string? Indications { get; init => field = value.TrimToNull(); }

  [Required]
  public AddressStreetDTO? Street { get; init; }

  public AddressStreetDTO? StreetA { get; init; }

  public AddressStreetDTO? StreetB { get; init; }
}
