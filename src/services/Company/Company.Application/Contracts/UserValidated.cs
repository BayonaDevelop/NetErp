using Commons.Messaging.Contracts;

namespace Company.Application.Contracts;

[MessageName("Identity:UserValidated")]
public sealed record UserValidated(
  Guid SagaId, MessageOutcome Outcome, IReadOnlyList<MessageErrorDTO> Errors, string? PasswordHash, int? RoleId)
  : ISagaMessage;
