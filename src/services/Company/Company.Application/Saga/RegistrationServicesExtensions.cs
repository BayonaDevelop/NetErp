using Microsoft.Extensions.DependencyInjection;
using Saga.Orchestration;

namespace Company.Application.Saga;

public static class RegistrationServicesExtensions
{
  public static IServiceCollection AddCompanyRegistration(this IServiceCollection services) =>
    services
      .AddSingleton(new RegistrationTimeouts())
      .AddSingleton<SagaTimeouts>(provider => provider.GetRequiredService<RegistrationTimeouts>())
      .AddScoped<RegistrationContext>();
}
