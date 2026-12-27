using Commons.Messaging.Contracts;

namespace Addresses.Application.Contracts;

[MessageName("Addresses:RegisterAddress")]
public sealed record RegisterAddress(Guid SagaId, string Language, AddressDataDTO Address) : ILocalizedMessage;
