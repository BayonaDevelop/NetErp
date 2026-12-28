namespace Identity.Application.Dto.Requests;

public sealed record UserCredentialsDTO
{
  public string? Email { get; init => field = value?.Trim(); }

  public string? Password { get; init; }
}
