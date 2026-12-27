using Company.Domain.Repositories;
using Company.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Company.Infrastructure.Repositories;

public sealed class CompanyRepository(CompanyDbContext context) : ICompanyRepository
{
  public async Task<bool> ExistsAsync(string rfc, CancellationToken cancellationToken) =>
    await context.Companies.AnyAsync(company => company.Rfc.CompareTo(rfc) == 0, cancellationToken)
      .ConfigureAwait(false);
}
