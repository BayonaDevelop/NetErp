using Commons.Mediator;
using Company.Domain.Repositories;

namespace Company.Application.Registration;

public sealed class GetTaxRegimeQueryHandler(ITaxRegimeRepository repository)
  : IQueryHandler<GetTaxRegimeQuery, TaxRegimeDTO?>
{
  public async Task<TaxRegimeDTO?> HandleAsync(GetTaxRegimeQuery query, CancellationToken cancellationToken)
  {
    var regime = await repository.FindAsync(query.Code, cancellationToken).ConfigureAwait(false);
    return regime is null ? null : new TaxRegimeDTO(regime.AppliesToIndividuals, regime.AppliesToLegalEntities);
  }
}
