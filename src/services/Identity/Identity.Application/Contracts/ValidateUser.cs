using Commons.Messaging.Contracts;

namespace Identity.Application.Contracts;

[MessageName("Identity:ValidateUser")]
public sealed record ValidateUser(Guid SagaId, string Language, string? Email, string? Password, string RoleName)
  : ILocalizedMessage;
