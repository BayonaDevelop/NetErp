using Commons.Mediator;

namespace Identity.Application.Session;

public sealed record LoginCommand(LoginDTO Credentials) : ICommand<TokensDTO>;
