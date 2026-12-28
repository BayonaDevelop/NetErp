using Commons.Mediator;

namespace Company.Application.Queries;

public sealed record CompanyExistsQuery(string Rfc) : IQuery<bool>;
