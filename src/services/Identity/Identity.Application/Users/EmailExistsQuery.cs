using Commons.Mediator;

namespace Identity.Application.Users;

public sealed record EmailExistsQuery(string Email, long CompanyId) : IQuery<bool>;
