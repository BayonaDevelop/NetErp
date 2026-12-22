namespace Identity.Domain.Entities;

public partial class RefreshToken
{
  public int Id { get; set; }

  public Guid UserId { get; set; }

  public string TokenHash { get; set; } = string.Empty;

  public DateTime ExpiresAt { get; set; }

  public DateTime? RevokedAt { get; set; }

  public string? CreatedByIp { get; set; }

  public DateTime CreatedAt { get; set; }

  public virtual User User { get; set; } = null!;
}
