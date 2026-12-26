using Commons.Messaging.Contracts;

namespace Identity.Application.Contracts;

[MessageName("Identity:UserRegistered")]
public sealed record UserRegistered(
  Guid SagaId, MessageOutcome Outcome, IReadOnlyList<MessageErrorDTO> Errors, Guid? UserId) : ISagaMessage;
