using Commons.Mediator;
using Identity.Application.Dto.Responses;

namespace Identity.Application.Queries;

public sealed record GetLoggedOutAtQuery(Guid UserId) : IQuery<SessionStateDTO>;
