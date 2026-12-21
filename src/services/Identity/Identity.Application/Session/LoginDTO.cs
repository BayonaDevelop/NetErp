namespace Identity.Application.Session;

public sealed record LoginDTO
{
  public string? Email { get; init => field = value?.Trim(); }

  public string? Password { get; init; }

  public long? CompanyId { get; init; }
}
