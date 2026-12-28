using Commons.Mediator;

namespace Identity.Application.Session;

public sealed record LogoutCommand(Guid UserId) : ICommand<bool>;
