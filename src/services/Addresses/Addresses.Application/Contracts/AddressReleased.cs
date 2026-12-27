using Commons.Messaging.Contracts;

namespace Addresses.Application.Contracts;

[MessageName("Addresses:AddressReleased")]
public sealed record AddressReleased(Guid SagaId) : ISagaMessage;
