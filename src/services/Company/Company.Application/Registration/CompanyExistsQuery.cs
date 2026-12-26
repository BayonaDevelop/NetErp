using Commons.Mediator;

namespace Company.Application.Registration;

public sealed record CompanyExistsQuery(string Rfc) : IQuery<bool>;
