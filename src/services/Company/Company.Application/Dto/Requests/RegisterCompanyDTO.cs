using System.ComponentModel.DataAnnotations;
using Company.Application.Common;

namespace Company.Application.Dto.Requests;

public sealed record RegisterCompanyDTO
{
  public const int LegalEntityRfcLength = 12;
  public const int IndividualRfcLength = 13;
  public const int CurpLength = 18;
  public const int TaxRegimeLength = 3;

  [Required]
  [StringLength(IndividualRfcLength, MinimumLength = LegalEntityRfcLength)]
  public string? Rfc { get; init => field = value.TrimToNull()?.ToUpperInvariant(); }

  [MaxLength(CurpLength)]
  public string? Curp { get; init => field = value.TrimToNull()?.ToUpperInvariant(); }

  [Required]
  public string? LegalName { get; init => field = value.TrimToNull(); }

  public string? CommercialName { get; init => field = value.TrimToNull(); }

  [Required]
  [StringLength(TaxRegimeLength, MinimumLength = TaxRegimeLength)]
  public string? TaxRegime { get; init => field = value.TrimToNull(); }

  [Required]
  public CompanyAddressDTO? Address { get; init; }

  [Required]
  public CompanyUserDTO? User { get; init; }
}
