using Commons.Mediator;

namespace Identity.Application.Queries;

public sealed record RoleExistsQuery(int RoleId) : IQuery<bool>;
