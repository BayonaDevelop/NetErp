using Commons.Messaging.Contracts;

namespace Identity.Application.Contracts;

[MessageName("Identity:UserReleased")]
public sealed record UserReleased(Guid SagaId) : ISagaMessage;
