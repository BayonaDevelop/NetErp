namespace Identity.Application.Dto.Requests;

public sealed record RefreshTokenDTO
{
  public string? RefreshToken { get; init; }
}
