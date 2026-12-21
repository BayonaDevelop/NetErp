using Commons.Mediator;
using Identity.Domain.Repositories;

namespace Identity.Application.Users;

public sealed class EmailExistsQueryHandler(IUserRepository repository) : IQueryHandler<EmailExistsQuery, bool>
{
  public async Task<bool> HandleAsync(EmailExistsQuery query, CancellationToken cancellationToken) =>
    await repository.EmailExistsAsync(query.Email, query.CompanyId, cancellationToken).ConfigureAwait(false);
}
