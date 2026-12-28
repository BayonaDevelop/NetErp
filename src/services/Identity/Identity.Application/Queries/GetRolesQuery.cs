using Commons.Mediator;

namespace Identity.Application.Roles;

public sealed record GetRolesQuery : IQuery<IReadOnlyList<RoleDTO>>;
