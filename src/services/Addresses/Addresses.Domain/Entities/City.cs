namespace Addresses.Domain.Entities;

public partial class City : ICatalogEntity
{
  public int CountryId { get; set; }
  public long Id { get; set; }
  public int Code { get; set; }
  public string? Iso { get; set; }
  public required string Name { get; set; }
  public string? CoatOfArms { get; set; }

  public virtual Country Country { get; set; } = null!;
  public virtual ICollection<Municipality> Municipalities { get; set; } = [];
}
