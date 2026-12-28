using Commons.Mediator;
using Identity.Application.Dto.Responses;

namespace Identity.Application.Queries;

public sealed record GetRolesQuery : IQuery<IReadOnlyList<RoleDTO>>;
