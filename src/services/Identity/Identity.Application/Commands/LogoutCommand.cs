using Commons.Mediator;

namespace Identity.Application.Commands;

public sealed record LogoutCommand(Guid UserId) : ICommand<bool>;
