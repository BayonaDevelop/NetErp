using Commons.Mediator;

namespace Addresses.Application.Catalogs.Exists;

public sealed record SettlementTypeExistsQuery(int SettlementTypeId) : IQuery<bool>;
