using Commons.Mediator;

namespace Identity.Application.Session;

public sealed record LogoutCommand(int UserId) : ICommand<bool>;
