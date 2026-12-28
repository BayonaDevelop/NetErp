namespace Identity.Application.Dto.Responses;

public sealed record TokensDTO(string AccessToken, string TokenType, int ExpiresIn, string RefreshToken);
