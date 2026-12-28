using Commons.Mediator;
using Company.Application.Dto.Responses;

namespace Company.Application.Queries;

public sealed record GetTaxRegimeQuery(string Code) : IQuery<TaxRegimeDTO?>;
