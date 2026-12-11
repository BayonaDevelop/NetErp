namespace Addresses.Domain.Entities;

public partial class Municipality : ICatalogEntity
{
  public long CityId { get; set; }
  public long Id { get; set; }
  public int Code { get; set; }
  public string? Iso { get; set; }
  public required string Name { get; set; }

  public virtual City City { get; set; } = null!;
  public virtual ICollection<Locality> Localities { get; set; } = [];
}
