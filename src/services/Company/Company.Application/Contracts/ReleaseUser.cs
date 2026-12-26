using Commons.Messaging.Contracts;

namespace Company.Application.Contracts;

[MessageName("Identity:ReleaseUser")]
public sealed record ReleaseUser(Guid SagaId, string Language, long? CompanyId) : ILocalizedMessage;
