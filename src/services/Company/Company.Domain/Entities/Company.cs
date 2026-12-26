namespace Company.Domain.Entities;

public partial class Company
{
  public const int ActiveStatus = 1;

  public long? AddressId { get; set; }

  public long Id { get; set; }

  public string Rfc { get; set; } = string.Empty;

  public string? Curp { get; set; }

  public string LegalName { get; set; } = string.Empty;

  public string? CommercialName { get; set; }

  public string? TaxRegime { get; set; }

  public int Status { get; set; } = ActiveStatus;

  public virtual TaxRegime? Regime { get; set; }
}
