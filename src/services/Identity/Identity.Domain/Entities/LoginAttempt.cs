namespace Identity.Domain.Entities;

public partial class LoginAttempt
{
  public int Id { get; set; }

  public Guid? UserId { get; set; }

  public string Email { get; set; } = string.Empty;

  public bool Success { get; set; }

  public DateTime AttemptedAt { get; set; }

  public string? IpAddress { get; set; }

  public virtual User? User { get; set; }
}
