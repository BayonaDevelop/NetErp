using Commons.Mediator;

namespace Identity.Application.Registration;

public sealed record RegisterUserCommand(Guid SagaId, long CompanyId, string Email, string PasswordHash, int RoleId)
  : ICommand<Guid>;
