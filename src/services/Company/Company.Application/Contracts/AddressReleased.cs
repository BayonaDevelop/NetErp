using Commons.Messaging.Contracts;

namespace Company.Application.Contracts;

[MessageName("Addresses:AddressReleased")]
public sealed record AddressReleased(Guid SagaId) : ISagaMessage;
