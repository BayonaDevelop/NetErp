using System.Resources;
using Commons.I18n;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.AppServices;

public static class I18nServicesExtensions
{
  public static IServiceCollection RegistrationOfI18n(
    this IServiceCollection services, params ResourceManager[] specResources) =>
    services.AddMultiLanguageSupport(specResources);
}
