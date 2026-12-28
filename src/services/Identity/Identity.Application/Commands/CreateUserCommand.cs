using Commons.Mediator;

namespace Identity.Application.Users;

public sealed record CreateUserCommand(CreateUserDTO User) : ICommand<UserIdDTO>;
