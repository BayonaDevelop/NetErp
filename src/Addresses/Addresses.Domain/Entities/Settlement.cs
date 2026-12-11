namespace Addresses.Domain.Entities;

public partial class Settlement : ICatalogEntity
{
  public int SettlementTypeId { get; set; }
  public long LocalityId { get; set; }
  public long Id { get; set; }
  public int? Code { get; set; }
  public required string Name { get; set; }
  public string? ZipCode { get; set; }

  public virtual SettlementType SettlementType { get; set; } = null!;
  public virtual Locality Locality { get; set; } = null!;
  public virtual ICollection<Street> Streets { get; set; } = [];
}
