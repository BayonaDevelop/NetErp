using Commons.Mediator;

namespace Addresses.Application.Catalogs.Exists;

public sealed record LocalityExistsQuery(long LocalityId) : IQuery<bool>;
