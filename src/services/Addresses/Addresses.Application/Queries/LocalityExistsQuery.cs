using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed record LocalityExistsQuery(long LocalityId) : IQuery<bool>;
