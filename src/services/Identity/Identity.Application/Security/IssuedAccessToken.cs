namespace Identity.Application.Security;

public sealed record IssuedAccessToken(string Token, int ExpiresIn);
