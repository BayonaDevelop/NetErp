using Commons.Mediator;
using Company.Domain.Repositories;

namespace Company.Application.Registration;

public sealed class CompanyExistsQueryHandler(ICompanyRepository repository) : IQueryHandler<CompanyExistsQuery, bool>
{
  public async Task<bool> HandleAsync(CompanyExistsQuery query, CancellationToken cancellationToken) =>
    await repository.ExistsAsync(query.Rfc, cancellationToken).ConfigureAwait(false);
}
