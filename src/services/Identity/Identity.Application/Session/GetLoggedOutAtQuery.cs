using Commons.Mediator;

namespace Identity.Application.Session;

public sealed record GetLoggedOutAtQuery(int UserId) : IQuery<SessionStateDTO>;
