using Commons.Mediator;

namespace Identity.Application.Users;

public sealed record GetUserQuery(int Id) : IQuery<UserDTO>;
