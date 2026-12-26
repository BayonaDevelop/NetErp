namespace Company.Domain.Entities;

public partial class TaxRegime
{
  public string Code { get; set; } = string.Empty;

  public string Description { get; set; } = string.Empty;

  public bool AppliesToIndividuals { get; set; }

  public bool AppliesToLegalEntities { get; set; }

  public virtual ICollection<Company> Companies { get; set; } = [];
}
