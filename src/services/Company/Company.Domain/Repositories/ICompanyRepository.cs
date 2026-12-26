namespace Company.Domain.Repositories;

public interface ICompanyRepository
{
  Task<bool> ExistsAsync(string rfc, CancellationToken cancellationToken);
}
