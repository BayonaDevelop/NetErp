using Commons.Mediator;

namespace Identity.Application.Roles;

public sealed record RoleExistsQuery(int RoleId) : IQuery<bool>;
