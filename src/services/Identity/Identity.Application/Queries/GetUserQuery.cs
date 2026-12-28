using Commons.Mediator;
using Identity.Application.Dto.Responses;

namespace Identity.Application.Queries;

public sealed record GetUserQuery(Guid Id) : IQuery<UserDTO>;
