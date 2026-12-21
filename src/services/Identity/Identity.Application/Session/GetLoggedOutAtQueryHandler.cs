using Commons.Mediator;
using Identity.Domain.Repositories;

namespace Identity.Application.Session;

public sealed class GetLoggedOutAtQueryHandler(IUserRepository repository)
  : IQueryHandler<GetLoggedOutAtQuery, SessionStateDTO>
{
  public async Task<SessionStateDTO> HandleAsync(GetLoggedOutAtQuery query, CancellationToken cancellationToken)
  {
    var state = await repository.GetSessionStateAsync(query.UserId, cancellationToken).ConfigureAwait(false);
    return new SessionStateDTO(state is not null, state?.LoggedOutAt);
  }
}
