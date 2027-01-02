namespace Identity.Application.Dto.Responses;

public sealed record LoginResponseDTO(
  Guid UserId, string AccessToken, string TokenType, int ExpiresIn, string RefreshToken);
