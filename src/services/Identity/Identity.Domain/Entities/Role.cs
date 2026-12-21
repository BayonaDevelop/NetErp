namespace Identity.Domain.Entities;

public partial class Role
{
  public int Id { get; set; }

  public string Name { get; set; } = string.Empty;

  public string? NormalizedName { get; set; }

  public virtual ICollection<UserRole> UserRoles { get; set; } = [];
}
