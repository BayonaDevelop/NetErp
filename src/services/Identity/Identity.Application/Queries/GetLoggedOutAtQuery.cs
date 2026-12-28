using Commons.Mediator;

namespace Identity.Application.Session;

public sealed record GetLoggedOutAtQuery(Guid UserId) : IQuery<SessionStateDTO>;
