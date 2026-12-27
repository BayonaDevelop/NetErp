using Company.Domain.Entities;
using Company.Domain.Repositories;
using Company.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Company.Infrastructure.Repositories;

public sealed class TaxRegimeRepository(CompanyDbContext context) : ITaxRegimeRepository
{
  public async Task<TaxRegime?> FindAsync(string code, CancellationToken cancellationToken) =>
    await context.TaxRegimes.AsNoTracking()
      .FirstOrDefaultAsync(regime => regime.Code.CompareTo(code) == 0, cancellationToken)
      .ConfigureAwait(false);
}
