using Commons.Mediator;
using Identity.Application.Dto.Requests;
using Identity.Application.Dto.Responses;

namespace Identity.Application.Commands;

public sealed record LoginCommand(LoginDTO Credentials) : ICommand<LoginResponseDTO>;
