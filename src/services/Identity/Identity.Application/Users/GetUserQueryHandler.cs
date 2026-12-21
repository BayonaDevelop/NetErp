using Commons.ExceptionHandlers;
using Commons.Mediator;
using Identity.Application.Resources;
using Identity.Domain.Repositories;

namespace Identity.Application.Users;

public sealed class GetUserQueryHandler(IUserRepository repository) : IQueryHandler<GetUserQuery, UserDTO>
{
  public async Task<UserDTO> HandleAsync(GetUserQuery query, CancellationToken cancellationToken)
  {
    var user = await repository.FindByIdAsync(query.Id, cancellationToken).ConfigureAwait(false)
      ?? throw new NotFoundException(IdentityMessages.UserNotFound);
    return new UserDTO(user.Id, user.Email, user.IsActive);
  }
}
