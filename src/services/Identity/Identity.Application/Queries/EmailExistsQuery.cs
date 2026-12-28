using Commons.Mediator;

namespace Identity.Application.Queries;

public sealed record EmailExistsQuery(string Email) : IQuery<bool>;
