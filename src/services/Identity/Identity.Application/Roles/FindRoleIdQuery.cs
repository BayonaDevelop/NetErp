using Commons.Mediator;

namespace Identity.Application.Roles;

public sealed record FindRoleIdQuery(string Name) : IQuery<int?>;
