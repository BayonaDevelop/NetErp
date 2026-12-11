namespace Addresses.Domain.Entities;

public partial class Street : ICatalogEntity
{
  public long SettlementId { get; set; }
  public long Id { get; set; }
  public required string Name { get; set; }

  public virtual Settlement Settlement { get; set; } = null!;
}
