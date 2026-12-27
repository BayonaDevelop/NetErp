using Commons.Messaging.Contracts;

namespace Identity.Application.Contracts;

[MessageName("Identity:UserValidated")]
public sealed record UserValidated(
  Guid SagaId, MessageOutcome Outcome, IReadOnlyList<MessageErrorDTO> Errors, string? PasswordHash, int? RoleId)
  : ISagaMessage;
