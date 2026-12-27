using Company.Domain.Entities;

namespace Company.Domain.Repositories;

public interface ITaxRegimeRepository
{
  Task<TaxRegime?> FindAsync(string code, CancellationToken cancellationToken);
}
