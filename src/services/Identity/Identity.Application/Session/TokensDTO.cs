namespace Identity.Application.Session;

public sealed record TokensDTO(string AccessToken, string TokenType, int ExpiresIn, string RefreshToken);
