using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed record SettlementTypeExistsQuery(int SettlementTypeId) : IQuery<bool>;
