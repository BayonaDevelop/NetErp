using Commons.Messaging.Contracts;

namespace Company.Application.Contracts;

[MessageName("Addresses:RegisterAddress")]
public sealed record RegisterAddress(Guid SagaId, string Language, AddressDataDTO Address) : ILocalizedMessage;
