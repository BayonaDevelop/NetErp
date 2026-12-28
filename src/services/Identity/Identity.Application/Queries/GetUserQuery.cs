using Commons.Mediator;

namespace Identity.Application.Users;

public sealed record GetUserQuery(Guid Id) : IQuery<UserDTO>;
