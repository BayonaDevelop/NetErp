using Identity.Domain.Entities;

namespace Identity.Application.Session;

public sealed record SessionTokensDTO(TokensDTO Tokens, RefreshToken Stored);
