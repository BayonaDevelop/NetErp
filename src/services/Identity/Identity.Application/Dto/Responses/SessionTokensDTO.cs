using Identity.Domain.Entities;

namespace Identity.Application.Dto.Responses;

public sealed record SessionTokensDTO(TokensDTO Tokens, RefreshToken Stored);
