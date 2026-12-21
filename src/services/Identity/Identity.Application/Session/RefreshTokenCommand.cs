using Commons.Mediator;

namespace Identity.Application.Session;

public sealed record RefreshTokenCommand(RefreshTokenDTO Request) : ICommand<TokensDTO>;
