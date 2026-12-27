using Commons.Messaging.Contracts;

namespace Company.Application.Contracts;

[MessageName("Identity:RegisterUser")]
public sealed record RegisterUser(
  Guid SagaId, string Language, long CompanyId, string Email, string PasswordHash, int RoleId) : ILocalizedMessage;
