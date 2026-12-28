using Commons.Mediator;

namespace Company.Application.Registration;

public sealed record RegisterCompanyCommand(RegisterCompanyDTO Company) : ICommand<CompanyRegisteredDTO>;
