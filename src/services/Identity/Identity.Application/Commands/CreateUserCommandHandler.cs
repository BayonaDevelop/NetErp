using Commons.Mediator;
using Identity.Application.Dto.Responses;
using Identity.Application.Security;
using Identity.Domain.Entities;
using Identity.Domain.Repositories;

namespace Identity.Application.Commands;

public sealed class CreateUserCommandHandler(IUserRepository repository, IPasswordHashService passwords)
  : ICommandHandler<CreateUserCommand, UserIdDTO>
{
  public async Task<UserIdDTO> HandleAsync(CreateUserCommand command, CancellationToken cancellationToken)
  {
    var request = command.User;
    var user = new User
    {
      Id = Guid.CreateVersion7(),
      Email = request.Email!,
      PasswordHash = passwords.Hash(request.Password!),
      CompanyId = request.CompanyId!.Value,
      IsActive = request.IsActive,
      UserRoles = [new UserRole { RoleId = request.RoleId!.Value }]
    };
    await repository.AddAsync(user, cancellationToken).ConfigureAwait(false);
    return new UserIdDTO(user.Id);
  }
}
