namespace Addresses.Domain.Entities;

public partial class Locality : ICatalogEntity
{
  public long MunicipalityId { get; set; }
  public long Id { get; set; }
  public int Code { get; set; }
  public required string Name { get; set; }
  public bool IsUrban { get; set; }
  public decimal? Latitude { get; set; }
  public decimal? Longitude { get; set; }

  public virtual Municipality Municipality { get; set; } = null!;
  public virtual ICollection<Settlement> Settlements { get; set; } = [];
}
