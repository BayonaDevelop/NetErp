using Commons.Messaging.Contracts;

namespace Company.Application.Contracts;

[MessageName("Identity:UserReleased")]
public sealed record UserReleased(Guid SagaId) : ISagaMessage;
