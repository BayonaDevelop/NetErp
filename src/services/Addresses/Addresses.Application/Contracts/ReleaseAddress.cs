using Commons.Messaging.Contracts;

namespace Addresses.Application.Contracts;

[MessageName("Addresses:ReleaseAddress")]
public sealed record ReleaseAddress(Guid SagaId, string Language) : ILocalizedMessage;
