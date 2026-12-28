namespace Identity.Application.Session;

public sealed record RefreshTokenDTO
{
  public string? RefreshToken { get; init; }
}
