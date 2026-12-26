using Company.Application.Registration.Saga;
using Microsoft.Extensions.DependencyInjection;

namespace Company.Application.Registration;

public static class RegistrationServicesExtensions
{
  public static IServiceCollection AddCompanyRegistration(this IServiceCollection services) =>
    services
      .AddSingleton(new RegistrationTimeouts())
      .AddScoped<RegistrationContext>()
      .AddScoped<SagaWaiter>()
      .AddScoped<SagaRecovery>();
}
