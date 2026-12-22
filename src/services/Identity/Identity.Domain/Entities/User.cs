namespace Identity.Domain.Entities;

public partial class User
{
  public Guid Id { get; set; }

  public long CompanyId { get; set; }

  public string Email { get; set; } = string.Empty;

  public string PasswordHash { get; set; } = string.Empty;

  public bool IsActive { get; set; } = true;

  public DateTime CreatedAt { get; set; }

  public DateTime? UpdatedAt { get; set; }

  public DateTime? LoggedOutAt { get; set; }

  public virtual ICollection<UserRole> UserRoles { get; set; } = [];

  public virtual ICollection<LoginAttempt> LoginAttempts { get; set; } = [];

  public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}
