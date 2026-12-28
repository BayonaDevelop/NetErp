using System.ComponentModel.DataAnnotations;
using Company.Application.Contracts;

namespace Company.Application.Registration;

/// <summary>
/// Los datos del alta de direcciones de la spec 001, que es quien los valida.
/// </summary>
public sealed record CompanyAddressDTO
{
  private const int ZipCodeMaximumLength = 15;
  private const int NumberMaximumLength = 10;

  [MaxLength(ZipCodeMaximumLength)]
  public string? ZipCode { get; init; }

  [MaxLength(NumberMaximumLength)]
  public string? InternalNumber { get; init; }

  [MaxLength(NumberMaximumLength)]
  public string? ExternalNumber { get; init; }

  public string? Indications { get; init; }

  [Required]
  public CompanyAddressStreetDTO? Street { get; init; }

  public CompanyAddressStreetDTO? StreetA { get; init; }

  public CompanyAddressStreetDTO? StreetB { get; init; }

  public AddressDataDTO ToMessage() =>
    new(
      ZipCode, InternalNumber, ExternalNumber, Indications, Street?.ToMessage(), StreetA?.ToMessage(),
      StreetB?.ToMessage());
}
