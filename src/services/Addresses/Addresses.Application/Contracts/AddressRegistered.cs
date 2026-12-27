using Commons.Messaging.Contracts;

namespace Addresses.Application.Contracts;

[MessageName("Addresses:AddressRegistered")]
public sealed record AddressRegistered(
  Guid SagaId, MessageOutcome Outcome, IReadOnlyList<MessageErrorDTO> Errors, long? AddressId) : ISagaMessage;
