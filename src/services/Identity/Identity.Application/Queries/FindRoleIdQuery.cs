using Commons.Mediator;

namespace Identity.Application.Queries;

public sealed record FindRoleIdQuery(string Name) : IQuery<int?>;
