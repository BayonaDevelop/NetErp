using Commons.Messaging.Contracts;

namespace Company.Application.Contracts;

[MessageName("Identity:ValidateUser")]
public sealed record ValidateUser(Guid SagaId, string Language, string? Email, string? Password, string RoleName)
  : ILocalizedMessage;
