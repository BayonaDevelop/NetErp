using Commons.Mediator;
using Company.Application.Dto.Requests;
using Company.Application.Dto.Responses;

namespace Company.Application.Commands;

public sealed record RegisterCompanyCommand(RegisterCompanyDTO Company) : ICommand<CompanyRegisteredDTO>;
