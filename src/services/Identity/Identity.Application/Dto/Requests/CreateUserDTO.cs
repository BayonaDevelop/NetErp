namespace Identity.Application.Dto.Requests;

public sealed record CreateUserDTO
{
  public string? Email { get; init => field = value?.Trim(); }

  public string? Password { get; init; }

  public long? CompanyId { get; init; }

  public int? RoleId { get; init; }

  public bool IsActive { get; init; } = true;
}
