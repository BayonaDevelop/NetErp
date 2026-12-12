namespace Addresses.Domain.Entities;

public partial class SettlementType : ICatalogEntity
{
  public int Id { get; set; }
  public required string Name { get; set; }

  public virtual ICollection<Settlement> Settlements { get; set; } = [];
}
