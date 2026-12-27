using Commons.Mediator;

namespace Company.Application.Registration;

public sealed record GetTaxRegimeQuery(string Code) : IQuery<TaxRegimeDTO?>;
